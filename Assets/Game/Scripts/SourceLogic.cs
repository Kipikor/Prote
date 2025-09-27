using UnityEngine;

[RequireComponent(typeof(DraggableNode))]
public class SourceLogic : MonoBehaviour
{
    [Header("Настройки Источника")]
    [Tooltip("Какой ресурс производит этот источник?")]
    public ResourceType resourceToProduce;

    [Tooltip("Начальный и максимальный запас ресурсов в этом источнике. Когда он кончится, источник иссякнет.")]
    public int initialStock = 100;

    [Header("Настройки Отправки")]
    [Tooltip("Как часто источник пытается отправить ресурс дальше (в секундах).")]
    public float transferInterval = 0.5f;

    // --- Системные переменные ---
    private int currentStock; // Теперь это целое число, а не float
    private float transferTimer;
    private DraggableNode node;

    private void Awake()
    {
        node = GetComponent<DraggableNode>();
        currentStock = initialStock; // Задаем начальный запас при создании
    }

    private void Update()
    {
        // Если запас иссяк, мы больше ничего не делаем
        if (currentStock <= 0)
        {
            // TODO: В будущем здесь можно поменять внешний вид источника на "пустой"
            return;
        }

        // Пытаемся отправить ресурс по таймеру
        transferTimer += Time.deltaTime;
        if (transferTimer >= transferInterval)
        {
            transferTimer = 0;
            TryTransferResource();
        }
    }

    private void TryTransferResource()
    {
        // Ищем, куда можно отправить ресурс
        foreach (var connection in node.outgoingConnections)
        {
            if (connection.endNode != null)
            {
                IResourceReceiver receiver = connection.endNode.GetComponent<IResourceReceiver>();
                // Если нашли получателя, и он ГОТОВ принять наш ресурс
                if (receiver != null && receiver.CanAcceptResource(resourceToProduce))
                {
                    // Тратим ресурс из запаса и отправляем его
                    currentStock--;
                    connection.StartResourceTransfer(resourceToProduce);
                    Debug.Log($"Источник отправил 1 {resourceToProduce.resourceName}. Осталось в запасе: {currentStock}/{initialStock}");

                    // Отправляем только один ресурс за один раз и выходим
                    return;
                }
            }
        }
    }
}
