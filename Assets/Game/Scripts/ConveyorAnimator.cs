using System.Collections.Generic;
using UnityEngine;

// Этот скрипт будет жить на префабе ConnectionLine
public class ConveyorAnimator : MonoBehaviour
{
    [Header("Настройки Анимации")]
    [Tooltip("Префаб стрелочки, которая будет двигаться по конвейеру")]
    public GameObject arrowPrefab;

    [Tooltip("Скорость движения стрелочек (юнитов/сек)")]
    public float speed = 100f;

    [Tooltip("Расстояние между стрелочками на конвейере")]
    public float arrowSpacing = 75f;

    // --- Системные переменные ---
    private RectTransform startPoint;
    private RectTransform endPoint;
    private List<RectTransform> arrows = new List<RectTransform>();
    private float totalDistance;
    private bool isInitialized = false;

    // Этот метод вызывается извне (из ConnectionLine), чтобы запустить аниматор
    public void Initialize(RectTransform start, RectTransform end)
    {
        startPoint = start;
        endPoint = end;
        totalDistance = Vector2.Distance(start.anchoredPosition, end.anchoredPosition);

        // Если префаб стрелки не назначен или задан нулевой интервал, выходим
        if (arrowPrefab == null || arrowSpacing <= 0)
        {
            return;
        }

        // Уничтожаем старые стрелки, если они были созданы ранее
        foreach (var oldArrow in arrows)
        {
            if (oldArrow != null) Destroy(oldArrow.gameObject);
        }
        arrows.Clear();


        // Рассчитываем, сколько стрелок нужно, чтобы покрыть всю длину + 1 запасная для плавного цикла.
        // Используем Ceiling (округление вверх), чтобы гарантированно покрыть всю дистанцию.
        int arrowCount = Mathf.CeilToInt(totalDistance / arrowSpacing) + 1;
        
        for (int i = 0; i < arrowCount; i++)
        {
            // Меняем родителя: теперь стрелки создаются не ВНУТРИ линии, а РЯДОМ с ней, на той же панели.
            // Это решает проблему с неправильными координатами при повороте.
            GameObject arrowObj = Instantiate(arrowPrefab, transform.parent);
            RectTransform arrowRect = arrowObj.GetComponent<RectTransform>();
            arrows.Add(arrowRect);
        }

        isInitialized = true;
    }

    // Новый метод для уничтожения всех стрелок
    public void ClearArrows()
    {
        foreach (var arrow in arrows)
        {
            if (arrow != null)
            {
                Destroy(arrow.gameObject);
            }
        }
        arrows.Clear();
    }

    // Этот метод будет вызываться, когда длина конвейера меняется
    public void UpdateLength()
    {
        if (!isInitialized) return;

        totalDistance = Vector2.Distance(startPoint.anchoredPosition, endPoint.anchoredPosition);

        // Пересчитываем необходимое количество стрелок
        int requiredArrowCount = Mathf.CeilToInt(totalDistance / arrowSpacing) + 1;
        
        // Если стрелок не хватает - добавляем новые
        while (arrows.Count < requiredArrowCount)
        {
            GameObject arrowObj = Instantiate(arrowPrefab, transform.parent);
            RectTransform arrowRect = arrowObj.GetComponent<RectTransform>();
            arrows.Add(arrowRect);
        }
        
        // Лишние стрелки будут автоматически скрыты в методе Update, так что удалять их не нужно для производительности
    }

    void Update()
    {
        if (!isInitialized) return;

        // Представим себе бесконечную ленту со стрелками.
        // timelinePosition - это точка на этой ленте, которая сейчас находится в начале нашего конвейера.
        // Со временем она сдвигается вперед.
        float timelinePosition = -Time.time * speed;

        // Находим позицию первой стрелки, которая должна быть видна на экране (или чуть-чуть левее).
        // Мы округляем timelinePosition до ближайшего значения, кратного arrowSpacing.
        float firstArrowPos = Mathf.Floor(timelinePosition / arrowSpacing) * arrowSpacing;

        // Теперь размещаем каждую из наших стрелок из пула
        for(int i = 0; i < arrows.Count; i++)
        {
            // Позиция i-й стрелки на бесконечной ленте
            float currentArrowTimelinePos = firstArrowPos + (i * arrowSpacing);
            
            // Находим позицию стрелки относительно НАЧАЛА нашего видимого конвейера
            float posRelativeToView = currentArrowTimelinePos - timelinePosition;

            // Если стрелка находится дальше, чем длина нашего конвейера, она нам не нужна
            if (posRelativeToView > totalDistance)
            {
                arrows[i].gameObject.SetActive(false);
            }
            else
            {
                // Иначе - стрелка видима.
                arrows[i].gameObject.SetActive(true);
                
                // Превращаем ее позицию в прогресс от 0 до 1
                float progress = posRelativeToView / totalDistance;
                
                // Размещаем и поворачиваем
                arrows[i].anchoredPosition = Vector2.Lerp(startPoint.anchoredPosition, endPoint.anchoredPosition, progress);
                arrows[i].rotation = transform.rotation;
            }
        }
    }
}
