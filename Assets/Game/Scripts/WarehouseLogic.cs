using System.Collections.Generic;
using UnityEngine;

// "Подписываем контракт": этот скрипт теперь тоже подчиняется общим правилам приемки ресурсов
public class WarehouseLogic : MonoBehaviour, IResourceReceiver
{
    // Словарь для хранения всех ресурсов и их количества
    private Dictionary<ResourceType, int> storage = new Dictionary<ResourceType, int>();

    // Этот метод - часть контракта. Склад всегда готов принять ресурс.
    public bool CanAcceptResource(ResourceType resource)
    {
        return true;
    }

    // Публичный метод, который могут вызывать другие объекты (фабрики), чтобы положить ресурс на склад
    public void AddResource(ResourceType resource)
    {
        if (!storage.ContainsKey(resource))
        {
            storage[resource] = 0;
        }

        storage[resource]++;

        Debug.Log($"<color=cyan>Склад получил: {resource.resourceName}. Всего на складе: {storage[resource]}</color>");
    }

    // В будущем здесь могут быть методы для извлечения ресурсов
}
