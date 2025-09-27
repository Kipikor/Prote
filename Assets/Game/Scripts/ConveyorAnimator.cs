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

        // Если префаб стрелки не назначен, ничего не делаем
        if (arrowPrefab == null || totalDistance < arrowSpacing)
        {
            return;
        }

        // Создаем нужное количество стрелочек, чтобы заполнить конвейер
        int arrowCount = Mathf.FloorToInt(totalDistance / arrowSpacing);
        for (int i = 0; i < arrowCount; i++)
        {
            GameObject arrowObj = Instantiate(arrowPrefab, transform);
            RectTransform arrowRect = arrowObj.GetComponent<RectTransform>();
            arrows.Add(arrowRect);
        }

        isInitialized = true;
    }

    void Update()
    {
        if (!isInitialized) return;

        // Двигаем каждую стрелочку
        for (int i = 0; i < arrows.Count; i++)
        {
            // Вычисляем "прогресс" для этой стрелки, учитывая ее начальный сдвиг и время
            float initialOffset = (float)i / arrows.Count;
            float timeBasedOffset = (Time.time * speed / totalDistance) % 1.0f;
            float progress = (initialOffset + timeBasedOffset) % 1.0f;
            
            // Обновляем позицию и поворот
            arrows[i].anchoredPosition = Vector2.Lerp(startPoint.anchoredPosition, endPoint.anchoredPosition, progress);
            arrows[i].localRotation = transform.localRotation; // Поворачиваем стрелку так же, как и сам конвейер
        }
    }
}
