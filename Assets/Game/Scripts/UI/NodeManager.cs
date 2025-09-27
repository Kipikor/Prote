using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.InputSystem; // Добавляем новую систему ввода

public class NodeManager : MonoBehaviour
{
    public GameObject factoryPrefab;
    public GameObject warehousePrefab;
    public GameObject resourceSourcePrefab;
    public GameObject connectionLinePrefab;
    public GameObject resourceVisualPrefab; // Ссылка на префаб бегающей иконки

    public Transform nodeParent; // The parent transform for all nodes (e.g., a Panel)

    // --- Переменные для состояния рисования линии ---
    private bool isDrawingConnection = false;
    private ConnectionLine currentDrawingLine;
    private DraggableNode startNodeForConnection;


    void Update()
    {
        // Используем новую систему для проверки нажатия правой кнопки мыши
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

        // Используем новую систему для проверки отпускания правой кнопки мыши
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
        if (prefab != null && nodeParent != null)
        {
            GameObject newNode = Instantiate(prefab, nodeParent);
            // You can set a default position or let the user drag it from a palette
        }
    }

    public void CreateFactory()
    {
        CreateNode(factoryPrefab);
    }

    public void CreateWarehouse()
    {
        CreateNode(warehousePrefab);
    }

    public void CreateResourceSource()
    {
        CreateNode(resourceSourcePrefab);
    }

    private void StartDrawingConnection(DraggableNode start)
    {
        GameObject lineObj = Instantiate(connectionLinePrefab, nodeParent);
        currentDrawingLine = lineObj.GetComponent<ConnectionLine>();
        
        // Передаем в новую линию ссылку на префаб иконки
        currentDrawingLine.resourceVisualPrefab = this.resourceVisualPrefab;

        // Устанавливаем начальную точку и узел для линии
        currentDrawingLine.startPoint = start.GetComponent<RectTransform>();
        currentDrawingLine.startNode = start;
        
        // Create a temporary endpoint that follows the mouse
        GameObject tempEndPoint = new GameObject("TempEndPoint");
        tempEndPoint.transform.SetParent(nodeParent);
        RectTransform tempRect = tempEndPoint.AddComponent<RectTransform>();
        currentDrawingLine.endPoint = tempRect;
    }

    private void UpdateDrawingConnection()
    {
        Vector2 mousePos;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            nodeParent as RectTransform, 
            Mouse.current.position.ReadValue(), // Используем новую систему для получения позиции мыши
            null, 
            out mousePos);
        currentDrawingLine.endPoint.anchoredPosition = mousePos;
    }

    private void FinishDrawingConnection(DraggableNode endNode)
    {
        if (currentDrawingLine != null && startNodeForConnection != null && endNode != null && startNodeForConnection != endNode)
        {
            // Проверяем, существует ли уже соединение в этом направлении
            foreach (var connection in startNodeForConnection.outgoingConnections)
            {
                if (connection.endNode == endNode)
                {
                    Debug.Log("Соединение в этом направлении уже существует. Нельзя создать дубликат.");
                    Destroy(currentDrawingLine.gameObject); // Уничтожаем временную линию
                    ResetConnectionDrawing();
                    return; // Выходим из метода
                }
            }
            
            // Уничтожаем временную конечную точку, которая следовала за мышкой
            if(currentDrawingLine.endPoint != null)
            {
                Destroy(currentDrawingLine.endPoint.gameObject);
            }

            currentDrawingLine.endPoint = endNode.GetComponent<RectTransform>();
            currentDrawingLine.endNode = endNode;
            
            // "Фиксируем" линию и запускаем анимацию стрелок
            currentDrawingLine.FinalizeLine();

            // Регистрируем соединение в обоих узлах
            startNodeForConnection.outgoingConnections.Add(currentDrawingLine);
            endNode.incomingConnections.Add(currentDrawingLine);
        }
        else if (currentDrawingLine != null)
        {
            Destroy(currentDrawingLine.gameObject);
        }
        ResetConnectionDrawing();
    }

    private void CancelDrawingConnection()
    {
        if (currentDrawingLine != null)
        {
            Destroy(currentDrawingLine.gameObject);
        }
        ResetConnectionDrawing();
    }

    private DraggableNode GetNodeUnderMouse()
    {
        // This requires a GraphicRaycaster on the Canvas.
        // It will find the top-most UI element under the mouse.
        var eventData = new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current);
        eventData.position = Mouse.current.position.ReadValue(); // Используем новую систему для получения позиции мыши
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
