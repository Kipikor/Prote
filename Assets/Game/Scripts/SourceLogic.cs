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
    private float lastTransferTime;
    private int maxStorage = 10;
    private int currentStorage = 10;
    
    // --- НОВОЕ ПОЛЕ для "карусели" ---
    private int nextConnectionIndex = 0;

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
        if (currentStorage > 0 && node.outgoingConnections.Count > 0)
        {
            // --- НОВАЯ ЛОГИКА РАСПРЕДЕЛЕНИЯ ---

            // Начинаем поиск не с начала списка, а с того места, где остановились в прошлый раз.
            // Мы пройдем по всему списку один раз, чтобы найти работающее соединение.
            for (int i = 0; i < node.outgoingConnections.Count; i++)
            {
                // Вычисляем "реальный" индекс с учетом сдвига
                int connectionIndex = (nextConnectionIndex + i) % node.outgoingConnections.Count;
                var connection = node.outgoingConnections[connectionIndex];
                
                IResourceReceiver receiver = connection.endNode?.GetComponent<IResourceReceiver>();

                if (receiver != null && receiver.CanAcceptResource(resourceToProduce))
                {
                    currentStorage--;
                    connection.StartResourceTransfer(resourceToProduce);
                    Debug.Log($"Источник отправил 1 {resourceToProduce.resourceName}. Осталось в запасе: {currentStorage}/{maxStorage}");
                    
                    // Запоминаем, что в следующий раз нужно будет начать со следующего конвейера.
                    nextConnectionIndex = (connectionIndex + 1) % node.outgoingConnections.Count;
                    
                    return; // Ресурс отправлен, выходим из функции
                }
            }

            // Если мы прошли весь цикл и не нашли, кому отправить,
            // значит все приемники заняты. Просто ждем следующей попытки.
        }
    }
}
