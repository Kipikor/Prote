using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(RectTransform), typeof(ConveyorAnimator))]
public class ConnectionLine : MonoBehaviour
{
    // Трансформы для отрисовки линии
    public RectTransform startPoint;
    public RectTransform endPoint;

    // Логические узлы, которые соединяет линия
    public DraggableNode startNode;
    public DraggableNode endNode;

    // Сюда NodeManager будет передавать родительский контейнер для ресурсов
    public RectTransform resourceParent;

    // Сюда NodeManager положит ссылку на префаб бегающей иконки
    public GameObject resourceVisualPrefab;

    private RectTransform lineRect;
    private ConveyorAnimator animator; // Ссылка на наш новый аниматор
    private float lineWidth = 5f; // Возвращаем стандартную ширину
    private float lastDistance = -1f; // Для отслеживания изменений длины

    void Awake()
    {
        lineRect = GetComponent<RectTransform>();
        animator = GetComponent<ConveyorAnimator>(); // Получаем компонент аниматора
        Image lineImage = GetComponent<Image>();
        if (lineImage != null)
        {
            // Убираем все настройки Tiling, возвращаем к простому растягиванию
            lineImage.type = Image.Type.Tiled; 
        }
    }

    void Update()
    {
        if (startPoint != null && endPoint != null)
        {
            DrawLine();

            // Проверяем, изменилась ли длина линии, и если да - обновляем аниматор
            float currentDistance = Vector2.Distance(startPoint.anchoredPosition, endPoint.anchoredPosition);
            if (Mathf.Abs(currentDistance - lastDistance) > 0.1f)
            {
                lastDistance = currentDistance;
                animator.UpdateLength();
            }
        }
    }

    void DrawLine()
    {
        Vector2 startPos = startPoint.anchoredPosition;
        Vector2 endPos = endPoint.anchoredPosition;

        Vector2 direction = (endPos - startPos).normalized;
        float distance = Vector2.Distance(startPos, endPos);

        lineRect.sizeDelta = new Vector2(distance, lineWidth);
        lineRect.anchoredPosition = startPos + direction * distance / 2;
        lineRect.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(direction.y, direction.x) * Mathf.Rad2Deg);
    }

    // Этот метод теперь вызывается Источником или Фабрикой
    public void StartResourceTransfer(ResourceType resource)
    {
        if (endNode == null) return;

        // Пытаемся найти на конечном узле "получателя" ресурсов, который подчиняется нашим правилам
        IResourceReceiver receiver = endNode.GetComponent<IResourceReceiver>();

        // Если получателя нет, или он не может принять ресурс (занят/полон), то ничего не делаем
        if (receiver == null || !receiver.CanAcceptResource(resource))
        {
            return;
        }

        if (resourceVisualPrefab == null)
        {
            Debug.LogError("На конвейере не назначен 'resourceVisualPrefab'! Назначьте его в NodeManager.");
            // В качестве запасного варианта, доставляем ресурс мгновенно
            DeliverResourceDirectly(resource);
            return;
        }

        // Создаем новый объект иконки из префаба
        GameObject visualObj = Instantiate(resourceVisualPrefab);
        visualObj.transform.SetParent(resourceParent, false); // Помещаем ресурс в правильный контейнер
        ResourceVisual visual = visualObj.GetComponent<ResourceVisual>();

        // Уведомляем фабрику, что к ней едет ресурс, чтобы она "забронировала" место
        FactoryLogic factory = endNode.GetComponent<FactoryLogic>();
        if (factory != null)
        {
            factory.NotifyIncomingResource(resource);
        }

        // Запускаем иконку в путешествие
        visual.Initialize(resource, startPoint, endPoint, endNode);
    }
    
    // Новый метод, который вызывается, когда линия достроена
    public void FinalizeLine()
    {
        animator.Initialize(startPoint, endPoint);
    }

    // Новый метод для подчистки всех связанных объектов (например, стрелок)
    public void CleanUp()
    {
        animator.ClearArrows();
    }

    // Мгновенная доставка, если визуализация не настроена
    private void DeliverResourceDirectly(ResourceType resource)
    {
        IResourceReceiver receiver = endNode.GetComponent<IResourceReceiver>();
        if (receiver != null)
        {
            receiver.AddResource(resource);
        }
    }

    public void SetColor(Color color)
    {
        // This will require an Image component on the same GameObject.
        // We'll add it later when setting up the prefab.
        var image = GetComponent<UnityEngine.UI.Image>();
        if (image != null)
        {
            image.color = color;
        }
    }
}
