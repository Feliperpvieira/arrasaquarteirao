using UnityEngine;

/// <summary>
/// Marcador que liga o alinhamento automático à grade no Editor.
///
/// Coloque este componente na raiz de um prefab: toda instância desse prefab na
/// cena passa a ter as bordas alinhadas à grade sempre que for criada, movida ou
/// escalada no Editor. Quem faz o alinhamento é o script de Editor
/// AlinhamentoAutomaticoNaGrade (pasta Editor), que usa a mesma regra do menu
/// Tools > Alinhar bordas à grade.
///
/// Para deixar uma instância específica fora da grade, desmarque a caixa ao lado
/// do nome do componente no Inspector (enabled = false). A instância passa a ter
/// esse override e as demais continuam alinhadas.
///
/// O componente não tem efeito durante o jogo: não guarda dados e não executa
/// lógica em tempo de execução.
/// </summary>
public class AlinharNaGrade : MonoBehaviour
{
    // O Unity só mostra a caixa de ligar/desligar no Inspector para scripts que
    // declaram ao menos um método como OnEnable, Start ou Update. Este método
    // vazio existe apenas para que essa caixa apareça.
    void OnEnable()
    {
    }
}
