using System.Collections.Generic;
using UnityEngine;

[CreateAssetMenu(fileName = "Новый Рецепт", menuName = "Игра/Рецепт")]
public class Recipe : ScriptableObject
{
    [Tooltip("Список ресурсов, которые нужны для производства. Например: Дерево, Камень")]
    public List<ResourceType> inputResources;

    [Tooltip("Ресурс, который получается в результате. Например: Уголь")]
    public ResourceType outputResource;

    [Tooltip("Сколько секунд требуется на производство одной единицы")]
    public float productionTime = 5f;
}
