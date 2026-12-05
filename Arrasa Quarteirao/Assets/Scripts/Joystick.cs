using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;
using UnityEngine.EventSystems;
using System.Collections;

#if UNITY_EDITOR
using UnityEditor;
#endif

/// <summary>
/// Joystick virtual na tela, para controles de toque.
/// Recebe os eventos de arrastar do EventSystem da UI, converte a posição do dedo em um eixo de -1 a 1
/// (<see cref="joystickX"/> e <see cref="joystickY"/>) e move o gráfico da alavanca para acompanhar.
/// Ao soltar, o eixo volta ao centro gradualmente. JoystickController lê esses valores e os expõe aos outros scripts.
/// </summary>
[RequireComponent(typeof(RectTransform))]
public class Joystick : UIBehaviour, IBeginDragHandler, IEndDragHandler, IDragHandler
{

    /// <summary>Imagem da alavanca (a parte que se move), filha da área do joystick.</summary>
    [SerializeField]
    RectTransform _joystickGraphic;
    /// <summary>Valor atual do eixo, com magnitude limitada a 1.</summary>
    Vector2 _axis;
    /// <summary>Indica se o jogador está arrastando o joystick neste momento.</summary>
    bool _isDragging;
    /// <summary>Eixo vertical atual (-1 a 1). Oculto no Inspector porque é calculado em tempo de execução.</summary>
    [HideInInspector]
    public float joystickY;
    /// <summary>Eixo horizontal atual (-1 a 1). Oculto no Inspector porque é calculado em tempo de execução.</summary>
    [HideInInspector]
    public float joystickX;

    /// <summary>
    /// RectTransform deste objeto. É buscado na primeira leitura e guardado em _rectTransform,
    /// evitando a conversão a cada uso.
    /// </summary>
    RectTransform _rectTransform;
    public RectTransform rectTransform
    {
        get
        {
            if (!_rectTransform)
            {
                _rectTransform = transform as RectTransform;
            }
            return _rectTransform;
        }
    }

    /// <summary>
    /// Início do arraste: seleciona este objeto no EventSystem, converte o ponto tocado para
    /// coordenadas locais, normaliza pela metade do tamanho da área (resultando em -1 a 1) e aplica o eixo.
    /// Não faz nada se o componente estiver inativo.
    /// </summary>
    public void OnBeginDrag(PointerEventData eventData)
    {
        if (!IsActive())
        {
            return;
        }
        EventSystem.current.SetSelectedGameObject(gameObject, eventData);
        Vector2 newAxis = transform.InverseTransformPoint(eventData.position);
        newAxis.x /= rectTransform.sizeDelta.x * 0.5f;
        newAxis.y /= rectTransform.sizeDelta.y * 0.5f;
        SetAxisMS(newAxis);
        _isDragging = true;
    }

    /// <summary>Fim do arraste: libera o joystick para voltar ao centro em LateUpdate.</summary>
    public void OnEndDrag(PointerEventData eventData)
    {
        _isDragging = false;
    }

    /// <summary>
    /// Durante o arraste: converte a posição do dedo na tela para coordenadas locais do joystick
    /// (considerando a câmera do Canvas), normaliza para -1 a 1 e aplica o eixo.
    /// </summary>
    public void OnDrag(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, eventData.position, eventData.pressEventCamera, out _axis);
        _axis.x /= rectTransform.sizeDelta.x * 0.5f;
        _axis.y /= rectTransform.sizeDelta.y * 0.5f;
        SetAxisMS(_axis);
    }

    /// <summary>
    /// Marca o fim do arraste quando o objeto perde a seleção. A Unity não chama este método
    /// automaticamente, porque a classe não implementa IDeselectHandler; ele só roda se outro código chamá-lo.
    /// </summary>
    void OnDeselect()
    {
        _isDragging = false;
    }

    /// <summary>
    /// Quando o jogador não está arrastando, reduz o eixo a cada frame para que a alavanca volte ao centro.
    /// Abaixo de um valor pequeno (magnitude ao quadrado ≤ 0,1), o eixo é zerado de uma vez.
    /// </summary>
    void LateUpdate()
    {
        if (!_isDragging)
        {
            if (_axis != Vector2.zero)
            {
                Vector2 newAxis = _axis - (_axis * Time.deltaTime * 25.0f);
                if (newAxis.sqrMagnitude <= 0.1f)
                {
                    newAxis = Vector2.zero;
                }
                SetAxisMS(newAxis);
            }
        }
    }

    /// <summary>
    /// Define o eixo do joystick, limitando a magnitude a 1 (para que a diagonal não seja mais rápida),
    /// atualiza o gráfico da alavanca e copia os valores para os campos públicos.
    /// </summary>
    public void SetAxisMS(Vector2 axis)
    {
        _axis = Vector2.ClampMagnitude(axis, 1);
        UpdateJoystickGraphicMS();
        joystickY = _axis.y;
        joystickX = _axis.x;
    }

    /// <summary>
    /// Posiciona a alavanca conforme o eixo atual: com eixo de magnitude 1, ela fica a meia largura
    /// (ou meia altura, o que for maior) do centro.
    /// </summary>
    void UpdateJoystickGraphicMS()
    {
        if (_joystickGraphic)
        {
            _joystickGraphic.localPosition = _axis * Mathf.Max(rectTransform.sizeDelta.x, rectTransform.sizeDelta.y) * 0.5f;
        }
    }

// Só no editor: reposiciona a alavanca sempre que um valor é alterado no Inspector.
#if UNITY_EDITOR
 protected override void OnValidate() {
 base.OnValidate();
 UpdateJoystickGraphicMS();
 }
#endif
}