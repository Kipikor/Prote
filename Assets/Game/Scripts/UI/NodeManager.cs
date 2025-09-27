using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem;

public class NodeManager : MonoBehaviour
{
    public GameObject factoryPrefab;
    public GameObject warehousePrefab;
    public GameObject resourceSourcePrefab;
    public GameObject connectionLinePrefab;
    public GameObject resourceVisualPrefab;

    [Tooltip("Перетащите сюда вашу панель, которая является игровой областью")]
    public RectTransform gameAreaParent; 

    private RectTransform lineContainer;
    private RectTransform resourceContainer;
    private RectTransform nodeContainer;

    // --- Переменные для состояния рисования линии ---
    private bool isDrawingConnection = false;
    private ConnectionLine currentDrawingLine;
    private DraggableNode startNodeForConnection;


    void Awake()
    {
        if (gameAreaParent == null)
        {
            Debug.LogError("NodeManager: 'Game Area Parent' не назначен! Пожалуйста, перетащите вашу игровую панель в инспектор.", this);
            return;
        }
        
        // Убеждаемся, что на главном Canvas есть GraphicRaycaster
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas != null && canvas.GetComponent<GraphicRaycaster>() == null)
        {
            canvas.gameObject.AddComponent<GraphicRaycaster>();
        }

        // --- Создаем контейнеры в правильном порядке для отрисовки ---
        // 1. Контейнер для линий (будет отрисован первым, т.е. в самом низу)
        lineContainer = CreateContainer("LineContainer");
        
        // 2. Контейнер для ресурсов (над линиями)
        resourceContainer = CreateContainer("ResourceContainer");
        
        // 3. Контейнер для зданий (над всем остальным)
        nodeContainer = CreateContainer("NodeContainer");
    }
    
    private RectTransform CreateContainer(string name)
    {
        GameObject go = new GameObject(name);
        RectTransform rt = go.AddComponent<RectTransform>();
        rt.SetParent(gameAreaParent, false);
        
        // Растягиваем контейнер на всю родительскую панель
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.sizeDelta = Vector2.zero;
        rt.anchoredPosition = Vector2.zero;
        
        return rt;
    }


    void Update()
    {
        if (Mouse.current.rightButton.wasPressedThisFrame)
        {
            DraggableNode startNode = GetNodeUnderMouse();
            if (startNode != null)
            {
                isDrawingConnection = true;
                startNodeForConnection = startNode;
                StartDrawingConnection(startNodeForConnection);
            }
        }

        if (Mouse.current.rightButton.wasReleasedThisFrame)
        {
            if (isDrawingConnection)
            {
                DraggableNode endNode = GetNodeUnderMouse();
                if (endNode != null && endNode != startNodeForConnection)
                {
                    FinishDrawingConnection(endNode);
                }
                else
                {
                    CancelDrawingConnection();
                }
            }
        }

        if (isDrawingConnection && currentDrawingLine != null)
        {
            UpdateDrawingConnection();
        }
    }

    public void CreateNode(GameObject prefab)
    {
        if (prefab != null && nodeContainer != null)
        {
            Instantiate(prefab, nodeContainer);
        }
    }

    public void CreateFactory() => CreateNode(factoryPrefab);
    public void CreateWarehouse() => CreateNode(warehousePrefab);
    public void CreateResourceSource() => CreateNode(resourceSourcePrefab);

    private void StartDrawingConnection(DraggableNode start)
    {
        GameObject lineObj = Instantiate(connectionLinePrefab, lineContainer);
        currentDrawingLine = lineObj.GetComponent<ConnectionLine>();
        
        currentDrawingLine.resourceVisualPrefab = this.resourceVisualPrefab;
        currentDrawingLine.resourceParent = this.resourceContainer;

        currentDrawingLine.startPoint = start.GetComponent<RectTransform>();
        currentDrawingLine.startNode = start;
        
        GameObject tempEndPoint = new GameObject("TempEndPoint");
        tempEndPoint.transform.SetParent(lineContainer);
        RectTransform tempRect = tempEndPoint.AddComponent<RectTransform>();
        currentDrawingLine.endPoint = tempRect;

        currentDrawingLine.FinalizeLine();
    }

    private void UpdateDrawingConnection()
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            gameAreaParent, 
            Mouse.current.position.ReadValue(),
            null, 
            out Vector2 mousePos);
        currentDrawingLine.endPoint.anchoredPosition = mousePos;
    }

    private void FinishDrawingConnection(DraggableNode endNode)
    {
        // --- НОВАЯ ПРОВЕРКА: Нельзя заканчивать линию на источнике ---
        if (endNode != null && endNode.GetComponent<SourceLogic>() != null)
        {
            Debug.Log("Нельзя прокладывать конвейер К источнику ресурсов.");
            CancelDrawingConnection(); // Отменяем создание линии
            return;
        }
        
        if (currentDrawingLine != null && startNodeForConnection != null && endNode != null && startNodeForConnection != endNode)
        {
            foreach (var connection in startNodeForConnection.outgoingConnections)
            {
                if (connection.endNode == endNode)
                {
                    currentDrawingLine.CleanUp(); // Уничтожаем временные объекты
                    Destroy(currentDrawingLine.gameObject);
                    ResetConnectionDrawing();
                    return;
                }
            }
            
            if(currentDrawingLine.endPoint != null)
            {
                Destroy(currentDrawingLine.endPoint.gameObject);
            }

            currentDrawingLine.endPoint = endNode.GetComponent<RectTransform>();
            currentDrawingLine.endNode = endNode;
            
            currentDrawingLine.FinalizeLine();

            startNodeForConnection.outgoingConnections.Add(currentDrawingLine);
            endNode.incomingConnections.Add(currentDrawingLine);
        }
        else if (currentDrawingLine != null)
        {
            currentDrawingLine.CleanUp(); // Уничтожаем временные объекты
            Destroy(currentDrawingLine.gameObject);
        }
        ResetConnectionDrawing();
    }

    private void CancelDrawingConnection()
    {
        if (currentDrawingLine != null)
        {
            currentDrawingLine.CleanUp(); // Уничтожаем временные объекты
            Destroy(currentDrawingLine.gameObject);
        }
        ResetConnectionDrawing();
    }

    private DraggableNode GetNodeUnderMouse()
    {
        var eventData = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        eventData.position = Mouse.current.position.ReadValue();
        var results = new List<UnityEngine.EventSystems.RaycastResult>();
        UnityEngine.EventSystems.EventSystem.current.RaycastAll(eventData, results);
        
        foreach (var result in results)
        {
            var node = result.gameObject.GetComponent<DraggableNode>();
            if (node != null)
            {
                return node;
            }
        }
        return null;
    }

    private void ResetConnectionDrawing()
    {
        isDrawingConnection = false;
        startNodeForConnection = null;
        currentDrawingLine = null;
    }
}

