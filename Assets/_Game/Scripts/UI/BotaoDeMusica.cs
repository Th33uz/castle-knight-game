using TMPro;
using UnityEngine;

/// <summary>
/// Botao "MÚSICA: SIM / NÃO" do menu principal e da pausa. A tecla M faz o
/// mesmo em qualquer tela (AudioManager); o rotulo acompanha pelos dois caminhos.
/// </summary>
public class BotaoDeMusica : MonoBehaviour
{
    /// <summary>Ligado no OnClick do botao pelo gerador (UIBuilder).</summary>
    public void Alternar() => AudioManager.AlternarMusica();

    private void OnEnable()
    {
        AudioManager.OnMusicaMudou += AtualizarRotulo;
        AtualizarRotulo();
    }

    private void OnDisable()
    {
        AudioManager.OnMusicaMudou -= AtualizarRotulo;
    }

    private void AtualizarRotulo()
    {
        string rotulo = AudioManager.MusicaLigada ? "MÚSICA: SIM" : "MÚSICA: NÃO";

        // O botao tem dois textos (o rotulo e o brilho por baixo): os dois mudam.
        foreach (TMP_Text texto in GetComponentsInChildren<TMP_Text>(true))
            texto.text = rotulo;
    }
}
