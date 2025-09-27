using System.Collections.Generic;
using UnityEngine;

public interface IResourceProvider
{
    // Метод, который пытается "добыть" ресурс.
    // Возвращает true, если ресурс был найден и отправлен.
    // Возвращает false, если ресурса нет или он не может быть отправлен.
    // Добавляем 'requester', чтобы знать, КТО запрашивает ресурс.
    bool TryRequestResource(ResourceType resource, DraggableNode requester, HashSet<DraggableNode> visitedNodes);
}
