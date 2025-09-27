using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class DraggableNode : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private RectTransform rectTransform;
    private Canvas canvas;
    private CanvasGroup canvasGroup;

    // Списки для хранения всех входящих и исходящих соединений
    public List<ConnectionLine> incomingConnections = new List<ConnectionLine>();
    public List<ConnectionLine> outgoingConnections = new List<ConnectionLine>();

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        canvas = GetComponentInParent<Canvas>();
        canvasGroup = gameObject.AddComponent<CanvasGroup>();
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        // Реагируем только на левую кнопку мыши
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        Debug.Log("OnBeginDrag");
        canvasGroup.alpha = .6f;
        canvasGroup.blocksRaycasts = false;
    }

    public void OnDrag(PointerEventData eventData)
    {
        // Реагируем только на левую кнопку мыши
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        rectTransform.anchoredPosition += eventData.delta / canvas.scaleFactor;
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        // Реагируем только на левую кнопку мыши
        if (eventData.button != PointerEventData.InputButton.Left)
            return;

        Debug.Log("OnEndDrag");
        canvasGroup.alpha = 1f;
        canvasGroup.blocksRaycasts = true;
    }
}
