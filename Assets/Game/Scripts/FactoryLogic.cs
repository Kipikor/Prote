using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(DraggableNode))]
public class FactoryLogic : MonoBehaviour, IResourceReceiver
{
    // "Состояния" фабрики: свободна, работает, или выход заблокирован
    private enum FactoryState { Idle, Producing, Blocked, RequestingResources }
    private FactoryState currentState = FactoryState.Idle;

    [Header("Настройки Рецепта")]
    [Tooltip("Рецепт, по которому работает эта фабрика.")]
    public Recipe currentRecipe;

    [Header("Настройки Складов")]
    [Tooltip("Сколько партий ресурсов может хранить фабрика НА ВХОДЕ. 1 = ровно на одно производство.")]
    public int inputCapacityMultiplier = 1;

    [Tooltip("Сколько готовой продукции может хранить фабрика НА ВЫХОДЕ, прежде чем остановится.")]
    public int outputCapacity = 1;

    // --- СИСТЕМНЫЕ ПЕРЕМЕННЫЕ ---
    private Dictionary<ResourceType, int> inputStorage = new Dictionary<ResourceType, int>();
    private Dictionary<ResourceType, int> incomingResources = new Dictionary<ResourceType, int>();
    private int outputStorage = 0;

    private float productionTimer;
    private DraggableNode node;
    private Dictionary<ResourceType, int> requiredResources = new Dictionary<ResourceType, int>();
    
    // Словарь для отслеживания кулдаунов на запросы
    private Dictionary<ResourceType, float> requestCooldowns = new Dictionary<ResourceType, float>();
    private const float REQUEST_COOLDOWN = 1.0f; // 1 секунда

    void Awake() { node = GetComponent<DraggableNode>(); }
    void Start() { CacheRequiredResources(); }
    void OnValidate() { CacheRequiredResources(); }

    void CacheRequiredResources()
    {
        if (currentRecipe == null) return;
        requiredResources.Clear();
        foreach (var res in currentRecipe.inputResources)
        {
            if (!requiredResources.ContainsKey(res)) requiredResources[res] = 0;
            requiredResources[res]++;
        }
    }

    private void Update()
    {
        switch (currentState)
        {
            case FactoryState.Idle:
                if (CanProduce())
                {
                    StartProduction();
                }
                else
                {
                    // Если производить не можем, пытаемся заказать ресурсы
                    RequestNeededResources();
                }
                break;
            case FactoryState.RequestingResources:
                // В этом состоянии мы просто ждем, пока ресурсы прибудут.
                // Как только прибудет достаточно, CanProduce() вернет true, и мы перейдем в Idle, а оттуда в Producing.
                // Можно добавить таймер, чтобы запросы отправлялись не каждый кадр, а раз в секунду, например.
                // Для простоты пока оставим так. Если CanProduce все еще false, снова делаем запрос.
                if (CanProduce())
                {
                    currentState = FactoryState.Idle;
                }
                else
                {
                    RequestNeededResources();
                }
                break;
            case FactoryState.Producing:
                productionTimer += Time.deltaTime;
                if (productionTimer >= currentRecipe.productionTime) FinishProduction();
                break;
            case FactoryState.Blocked:
                TryTransferOutput();
                break;
        }
    }

    // --- НОВАЯ ЛОГИКА для запроса ресурсов ---
    private void RequestNeededResources()
    {
        // Переходим в состояние запроса
        currentState = FactoryState.RequestingResources;

        // Для каждого необходимого ресурса
        foreach (var required in requiredResources)
        {
            var resourceType = required.Key;
            var requiredAmount = required.Value;

            // Сколько у нас уже есть этого ресурса (на складе + в пути)
            int currentAmount = inputStorage.ContainsKey(resourceType) ? inputStorage[resourceType] : 0;
            int incomingAmount = incomingResources.ContainsKey(resourceType) ? incomingResources[resourceType] : 0;
            
            // Если ресурса не хватает
            if (currentAmount + incomingAmount < requiredAmount)
            {
                // Проверяем кулдаун, прежде чем отправлять новый запрос
                if (requestCooldowns.ContainsKey(resourceType) && Time.time < requestCooldowns[resourceType])
                {
                    continue; // Пропускаем, если еще не прошло время кулдауна для этого ресурса
                }

                bool providerFound = false;
                // Ищем поставщиков среди входящих соединений
                foreach (var inConnection in node.incomingConnections)
                {
                    var provider = inConnection.startNode.GetComponent<IResourceProvider>();
                    if (provider != null)
                    {
                        Debug.Log($"<color=yellow>Фабрика {gameObject.name} запрашивает {resourceType.resourceName} у поставщика {inConnection.startNode.name}.</color>");
                        
                        // Создаем новый HashSet для отслеживания пути запроса
                        var visitedNodes = new HashSet<DraggableNode> { this.node };
                        
                        if (provider.TryRequestResource(resourceType, this.node, visitedNodes))
                        {
                            providerFound = true;
                            // Больше не устанавливаем кулдаун здесь
                            break; // Переходим к следующему типу ресурса, как только нашли поставщика для текущего
                        }
                    }
                }

                if (!providerFound)
                {
                    Debug.Log($"<color=red>Фабрика {gameObject.name}: Ни один поставщик не может предоставить {resourceType.resourceName}.</color>");
                }

                // Устанавливаем кулдаун в любом случае (и при успехе, и при провале), 
                // чтобы не спамить запросами или сообщениями об ошибке каждый кадр.
                requestCooldowns[resourceType] = Time.time + REQUEST_COOLDOWN;
            }
        }
    }


    private void StartProduction()
    {
        currentState = FactoryState.Producing;
        productionTimer = 0f;
        foreach (var req in requiredResources) { inputStorage[req.Key] -= req.Value; }
        Debug.Log($"<color=orange>Фабрика НАЧАЛА производство: {currentRecipe.name}</color>");
    }

    private void FinishProduction()
    {
        outputStorage++;
        Debug.Log($"<color=green>Фабрика ЗАКОНЧИЛА производство: {currentRecipe.outputResource.resourceName}</color>. На выходе: {outputStorage}/{outputCapacity}");
        TryTransferOutput();
        currentState = outputStorage > 0 ? FactoryState.Blocked : FactoryState.Idle;
    }
    
    private void TryTransferOutput()
    {
        if (outputStorage <= 0) return;
        foreach (var connection in node.outgoingConnections)
        {
            IResourceReceiver receiver = connection.endNode?.GetComponent<IResourceReceiver>();
            if (receiver != null && receiver.CanAcceptResource(currentRecipe.outputResource))
            {
                connection.StartResourceTransfer(currentRecipe.outputResource);
                outputStorage--;
                Debug.Log($"<color=cyan>Фабрика отправила 1 {currentRecipe.outputResource.resourceName}</color>. На выходе: {outputStorage}/{outputCapacity}");
                if (outputStorage == 0) currentState = FactoryState.Idle;
                return;
            }
        }
    }

    private bool CanProduce()
    {
        if (currentRecipe == null || requiredResources.Count == 0 || outputStorage >= outputCapacity) return false;
        foreach (var req in requiredResources)
        {
            if (!inputStorage.ContainsKey(req.Key) || inputStorage[req.Key] < req.Value) return false;
        }
        return true;
    }

    public bool CanAcceptResource(ResourceType resource)
    {
        // Фабрика может принимать ресурсы, если она свободна или как раз находится в процессе запроса
        if (currentState != FactoryState.Idle && currentState != FactoryState.RequestingResources)
        {
            return false;
        }

        if (currentRecipe == null || !requiredResources.ContainsKey(resource)) return false;
        int maxAmount = requiredResources[resource] * inputCapacityMultiplier;
        int currentAmount = inputStorage.ContainsKey(resource) ? inputStorage[resource] : 0;
        int incomingAmount = incomingResources.ContainsKey(resource) ? incomingResources[resource] : 0;
        return (currentAmount + incomingAmount) < maxAmount;
    }

    public void AddResource(ResourceType resource)
    {
        if (incomingResources.ContainsKey(resource) && incomingResources[resource] > 0) incomingResources[resource]--;
        if (!inputStorage.ContainsKey(resource)) inputStorage[resource] = 0;
        inputStorage[resource]++;
        Debug.Log($"Фабрика получила: {resource.resourceName}. Всего на входе: {inputStorage[resource]}");
    }

    public void NotifyIncomingResource(ResourceType resource)
    {
        if (!incomingResources.ContainsKey(resource)) incomingResources[resource] = 0;
        incomingResources[resource]++;
        Debug.Log($"Фабрика: <color=yellow>Ожидается прибытие 1 {resource.resourceName}</color>. Всего в пути: {incomingResources[resource]}");
    }
}
