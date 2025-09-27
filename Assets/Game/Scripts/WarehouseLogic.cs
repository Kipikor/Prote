using System.Collections.Generic;
using UnityEngine;

// "Подписываем контракт": этот скрипт теперь тоже подчиняется общим правилам приемки ресурсов
public class WarehouseLogic : MonoBehaviour, IResourceReceiver, IResourceProvider
{
    // Словарь для хранения всех ресурсов и их количества
    private Dictionary<ResourceType, int> storage = new Dictionary<ResourceType, int>();
    private DraggableNode node;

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
        if (!storage.ContainsKey(resource))
        {
            storage[resource] = 0;
        }

        storage[resource]++;

        Debug.Log($"<color=cyan>Склад получил: {resource.resourceName}. Всего на складе: {storage[resource]}</color>");
    }

    // --- НОВАЯ ЛОГИКА для "отдавания" ресурсов ---
    public bool TryRequestResource(ResourceType resource)
    {
        // Проверяем, есть ли такой ресурс в наличии
        if (storage.ContainsKey(resource) && storage[resource] > 0)
        {
            // Находим конвейер, который ведет к запрашивающей фабрике (это должно быть единственное исходящее соединение для склада)
            // В будущем эту логику можно усложнить, если склад сможет снабжать несколько фабрик
            if (node.outgoingConnections.Count > 0)
            {
                var connection = node.outgoingConnections[0];
                
                // Проверяем, может ли получатель на том конце принять ресурс СЕЙЧАС
                IResourceReceiver receiver = connection.endNode?.GetComponent<IResourceReceiver>();
                if (receiver != null && receiver.CanAcceptResource(resource))
                {
                    storage[resource]--; // Уменьшаем количество на складе
                    connection.StartResourceTransfer(resource); // Запускаем отправку
                    Debug.Log($"<color=magenta>Склад отправил {resource.resourceName}. Осталось: {storage[resource]}</color>");
                    return true; // Сообщаем об успехе
                }
            }
        }
        
        return false; // Ресурса нет, или получатель не готов
    }
}
