using UnityEngine;
using UnityEngine.UI;

public class ResourceVisual : MonoBehaviour
{
    [Tooltip("Скорость движения иконки в 'юнитах' в секунду.")]
    public float speed = 150f;

    // === Системные переменные, которые заполняются автоматически ===
    private RectTransform rectTransform;
    private Image image;
    
    private RectTransform startPoint;
    private RectTransform endPoint;
    private DraggableNode targetNode;
    private ResourceType resourceType;

    private float progress = 0f;
    private float totalDistance;

    // Этот метод вызывается конвейером, чтобы "запустить" иконку в путь
    public void Initialize(ResourceType type, RectTransform start, RectTransform end, DraggableNode target)
    {
        resourceType = type;
        startPoint = start;
        endPoint = end;
        targetNode = target;

        rectTransform = GetComponent<RectTransform>();
        image = GetComponent<Image>();

        // Устанавливаем иконку и начальную позицию
        image.sprite = resourceType.icon;
        // transform.SetParent(start.parent, false); // Родитель теперь устанавливается в ConnectionLine
        rectTransform.anchoredPosition = start.anchoredPosition;

        totalDistance = Vector2.Distance(start.anchoredPosition, end.anchoredPosition);
    }

    void Update()
    {
        if (startPoint != null && endPoint != null)
        {
            // Обновляем общую дистанцию на каждом кадре, если точки могут двигаться
            totalDistance = Vector2.Distance(startPoint.anchoredPosition, endPoint.anchoredPosition);

            if (totalDistance > 0)
            {
                // Двигаемся вперед, основываясь на скорости, а не на времени
                progress += (speed * Time.deltaTime) / totalDistance;

                // Обновляем позицию, интерполируя между началом и концом
                rectTransform.anchoredPosition = Vector2.Lerp(startPoint.anchoredPosition, endPoint.anchoredPosition, progress);

                // Если добрались до конца
                if (progress >= 1f)
                {
                    DeliverResource();
                    Destroy(gameObject);
                }
            }
            else
            {
                // Если дистанция 0, доставляем мгновенно
                DeliverResource();
                Destroy(gameObject);
            }
        }
    }

    // "Передаем" ресурс в конечную точку
    private void DeliverResource()
    {
        if (targetNode != null)
        {
            // Ищем любого, кто подчиняется правилам приема ресурсов, и передаем ему ресурс
            IResourceReceiver receiver = targetNode.GetComponent<IResourceReceiver>();
            if (receiver != null)
            {
                receiver.AddResource(resourceType);
            }
        }
    }
}
