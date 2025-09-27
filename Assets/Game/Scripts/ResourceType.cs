using UnityEngine;

// Этот атрибут позволяет создавать новые типы ресурсов прямо в редакторе Unity
// через меню Assets -> Create -> Игра -> Тип Ресурса
[CreateAssetMenu(fileName = "Новый Тип Ресурса", menuName = "Игра/Тип Ресурса")]
public class ResourceType : ScriptableObject
{
    [Tooltip("Название ресурса, которое будет видно игроку. Например: Дерево")]
    public string resourceName; // Название ресурса

    [Tooltip("Иконка ресурса, которая будет отображаться в интерфейсе")]
    public Sprite icon; // Картинка для ресурса

    [Tooltip("Краткое описание ресурса для игрока")]
    public string description; // Описание
}
