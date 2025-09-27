using System.Collections.Generic;
using UnityEngine;
using System.Linq;

// "Подписываем контракт": этот скрипт теперь тоже подчиняется общим правилам приемки ресурсов
public class WarehouseLogic : MonoBehaviour, IResourceReceiver, IResourceProvider
{
    [SerializeField] private ResourceType[] availableResourceTypes;
    // Словарь для хранения всех ресурсов и их количества
    private Dictionary<ResourceType, int> storage = new Dictionary<ResourceType, int>();
    private Dictionary<ResourceType, int> incomingResources = new Dictionary<ResourceType, int>();
    private DraggableNode node;
    
    // Словарь для отслеживания кулдаунов на запросы вверх по цепочке
    private Dictionary<ResourceType, float> upstreamRequestCooldowns = new Dictionary<ResourceType, float>();
    private const float UPSTREAM_REQUEST_COOLDOWN = 1.0f; // 1 секунда

    // --- НОВАЯ СИСТЕМА ОЧЕРЕДИ ЗАПРОСОВ ---
    private Dictionary<ResourceType, Queue<DraggableNode>> pendingRequests = new Dictionary<ResourceType, Queue<DraggableNode>>();


    void Awake()
    {
        node = GetComponent<DraggableNode>();
    }

    // Этот метод - часть контракта. Склад всегда готов принять ресурс.
    public bool CanAcceptResource(ResourceType resource)
    {
        return true;
    }

    // Публичный метод, который могут вызывать другие объекты (фабрики), чтобы положить ресурс на склад
    public void AddResource(ResourceType resource)
    {
        // Когда ресурс прибывает, уменьшаем счетчик "в пути"
        if (incomingResources.ContainsKey(resource) && incomingResources[resource] > 0)
        {
            incomingResources[resource]--;
        }

        if (!storage.ContainsKey(resource))
        {
            storage[resource] = 0;
        }

        storage[resource]++;

        Debug.Log($"<color=cyan>Склад получил: {resource.resourceName}. Всего на складе: {storage[resource]}</color>");

        // --- ОБРАБОТКА ОЧЕРЕДИ ---
        // Если кто-то ждал этот ресурс, немедленно пытаемся его отправить.
        if (pendingRequests.ContainsKey(resource) && pendingRequests[resource].Count > 0)
        {
            DraggableNode waitingRequester = pendingRequests[resource].Dequeue();
            if (waitingRequester != null)
            {
                Debug.Log($"Склад {gameObject.name} обрабатывает отложенный запрос на {resource.resourceName} от {waitingRequester.name}");
                // Повторно вызываем TryRequestResource, теперь у нас точно есть ресурс на складе.
                TryRequestResource(resource, waitingRequester, new HashSet<DraggableNode>());
            }
        }
    }

    // Метод для регистрации ресурсов, которые уже едут к нам
    public void NotifyIncomingResource(ResourceType resource)
    {
        if (!incomingResources.ContainsKey(resource))
        {
            incomingResources[resource] = 0;
        }
        incomingResources[resource]++;
        Debug.Log($"Склад {gameObject.name} уведомлен о прибытии {resource.resourceName}. Всего в пути: {incomingResources[resource]}");
    }

    // --- НОВАЯ ЛОГИКА для "отдавания" ресурсов ---
    public bool TryRequestResource(ResourceType resource, DraggableNode requester, HashSet<DraggableNode> visitedNodes)
    {
        // ПРОВЕРКА НА ЦИКЛ: Если мы уже были в этом узле в рамках ОДНОГО запроса, выходим.
        if (visitedNodes.Contains(this.node))
        {
            return false;
        }

        // 1. Пытаемся выполнить запрос из собственных запасов
        if (storage.ContainsKey(resource) && storage[resource] > 0)
        {
            // Ищем конвейер, который ведет именно к тому, кто запросил ресурс
            foreach (var connection in node.outgoingConnections)
            {
                if (connection.endNode == requester)
                {
                    IResourceReceiver receiver = connection.endNode?.GetComponent<IResourceReceiver>();
                    if (receiver != null && receiver.CanAcceptResource(resource))
                    {
                        storage[resource]--;
                        connection.StartResourceTransfer(resource);
                        Debug.Log($"<color=magenta>Склад (свои запасы) отправил {resource.resourceName} для {requester.name}. Осталось: {storage[resource]}</color>");
                        return true;
                    }
                }
            }
        }
        
        // 2. Если своих запасов нет, ставим запрос в очередь и пытаемся заказать у поставщиков
        
        // Инициализируем очередь, если ее нет
        if (!pendingRequests.ContainsKey(resource))
        {
            pendingRequests[resource] = new Queue<DraggableNode>();
        }

        // Убедимся, что этот запрашивающий еще не в очереди, чтобы избежать дублирования
        if (!pendingRequests[resource].Contains(requester))
        {
            pendingRequests[resource].Enqueue(requester);
            Debug.Log($"Склад {gameObject.name} поставил в очередь запрос на {resource.resourceName} от {requester.name}");
        }

        // Проверяем кулдаун на заказ у ВЕРХНИХ поставщиков
        if (upstreamRequestCooldowns.ContainsKey(resource) && Time.time < upstreamRequestCooldowns[resource])
        {
            return false; // Мы уже заказали этот ресурс недавно, ждем.
        }

        // Добавляем текущий узел в путь для рекурсивных вызовов
        visitedNodes.Add(this.node);

        // Ищем поставщиков среди входящих соединений
        foreach (var inConnection in node.incomingConnections)
        {
            var provider = inConnection.startNode.GetComponent<IResourceProvider>();
            if (provider != null)
            {
                // Пытаемся сделать запрос к поставщику, передавая тот же HashSet
                if (provider.TryRequestResource(resource, this.node, visitedNodes))
                {
                    Debug.Log($"<color=gray>Склад {gameObject.name} заказал {resource.resourceName} у поставщика {inConnection.startNode.name}.</color>");
                    NotifyIncomingResource(resource); // Увеличиваем счетчик ожидаемых ресурсов
                    
                    upstreamRequestCooldowns[resource] = Time.time + UPSTREAM_REQUEST_COOLDOWN;
                    
                    // ВАЖНО: Убираем себя из пути перед успешным выходом
                    visitedNodes.Remove(this.node);
                    return true; 
                }
            }
        }

        // ВАЖНО: Убираем себя из пути перед провальным выходом
        visitedNodes.Remove(this.node);
        return false;
    }
}
