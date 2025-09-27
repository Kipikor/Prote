using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(DraggableNode))]
public class FactoryLogic : MonoBehaviour, IResourceReceiver
{
    // "Состояния" фабрики: свободна, работает, или выход заблокирован
    private enum FactoryState { Idle, Producing, Blocked }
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
                if (CanProduce()) StartProduction();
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
        // САМОЕ ГЛАВНОЕ ПРАВИЛО: фабрика принимает ресурсы, только если она "Свободна" (Idle).
        // Если она работает или заблокирована, она немедленно отказывает.
        if (currentState != FactoryState.Idle)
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
