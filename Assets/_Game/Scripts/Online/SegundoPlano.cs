#if UNITY_WEBGL && !UNITY_EDITOR
using System.Runtime.InteropServices;
#endif
using UnityEngine;

/// <summary>
/// Durante o online o jogo nao pode parar quando a janela perde o foco ou a aba
/// do navegador sai da frente: parado, ele nao responde ao Photon e a conexao cai
/// em ~10 s. Fora do online continua o comportamento normal (pausa sozinho).
/// </summary>
public static class SegundoPlano
{
#if UNITY_WEBGL && !UNITY_EDITOR
    [DllImport("__Internal")]
    private static extern void SegundoPlano_Ligar(int ligar);   // Assets/Plugins/WebGL/SegundoPlano.jslib
#endif

    public static void ManterVivo(bool ligar)
    {
#if !UNITY_EDITOR
        // Janela sem foco (alt-tab, clicar fora do jogo na pagina do itch.io).
        Application.runInBackground = ligar;
#endif

#if UNITY_WEBGL && !UNITY_EDITOR
        // Aba escondida: o navegador para o requestAnimationFrame; o plugin troca
        // o laco por setTimeout enquanto ela estiver escondida.
        SegundoPlano_Ligar(ligar ? 1 : 0);
#endif
    }
}
