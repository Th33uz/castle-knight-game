using UnityEngine;

/// <summary>
/// Faz a camera seguir o jogador com suavizacao, opcionalmente presa aos
/// limites da fase para nao mostrar o vazio fora do cenario.
/// </summary>
public class CameraFollow : MonoBehaviour
{
    [Header("Alvo")]
    [Tooltip("Quem a camera segue. Se ficar vazio, procura pela tag Player.")]
    [SerializeField] private Transform alvo;
    [SerializeField] private Vector2 deslocamento = new Vector2(0f, 1f);

    [Header("Suavizacao")]
    [Tooltip("Quanto maior, mais devagar a camera alcanca o jogador.")]
    [SerializeField] private float tempoDeSuavizacao = 0.15f;

    [Header("Limites da fase")]
    [SerializeField] private bool usarLimites = false;
    [SerializeField] private Vector2 limiteMinimo = new Vector2(-10f, -5f);
    [SerializeField] private Vector2 limiteMaximo = new Vector2(10f, 5f);

    private Vector3 velocidadeAtual;
    private Camera cam;

    // Todos os jogadores da cena (um ou dois). Com dois, a camera mira o meio
    // deles; quem morreu sai da conta ate reaparecer. O segundo heroi nasce no
    // Start do LevelManager, entao a lista e refeita de tempos em tempos.
    private readonly System.Collections.Generic.List<Transform> alvos = new System.Collections.Generic.List<Transform>();
    private float proximaBusca;
    private Vector3 ultimoCentro;

    private void Awake()
    {
        cam = GetComponent<Camera>();
    }

    private void Start()
    {
        BuscarJogadores();

        // Comeca ja enquadrada, sem aquele deslize inicial.
        if (TemAlvo)
            transform.position = PosicaoDesejada();
    }

    // LateUpdate roda depois de todo movimento do frame, evitando tremedeira.
    private void LateUpdate()
    {
        if (Time.time >= proximaBusca)
            BuscarJogadores();

        if (!TemAlvo)
            return;

        transform.position = Vector3.SmoothDamp(
            transform.position,
            PosicaoDesejada(),
            ref velocidadeAtual,
            tempoDeSuavizacao);
    }

    private bool TemAlvo => alvo != null || alvos.Count > 0;

    private void BuscarJogadores()
    {
        proximaBusca = Time.time + 0.5f;
        alvos.Clear();

        // Online cada tela segue so o proprio heroi: o parceiro pode estar longe.
        if (RedeOnline.Ativa)
        {
            if (RedeOnline.JogadorLocal != null)
                alvos.Add(RedeOnline.JogadorLocal.transform);
            return;
        }

        foreach (GameObject go in GameObject.FindGameObjectsWithTag("Player"))
            alvos.Add(go.transform);

        if (alvo != null && !alvos.Contains(alvo))
            alvos.Add(alvo);
    }

    /// <summary>Centro dos jogadores vivos; com todos mortos, fica onde estava.</summary>
    private Vector3 CentroDosAlvos()
    {
        Vector3 soma = Vector3.zero;
        int vivos = 0;

        foreach (Transform t in alvos)
        {
            if (t == null)
                continue;

            PlayerHealth vida = t.GetComponent<PlayerHealth>();
            if (vida != null && vida.Morto)
                continue;

            soma += t.position;
            vivos++;
        }

        if (vivos > 0)
            ultimoCentro = soma / vivos;
        else if (alvo != null && alvos.Count == 0)
            ultimoCentro = alvo.position;

        return ultimoCentro;
    }

    private Vector3 PosicaoDesejada()
    {
        Vector3 centro = CentroDosAlvos();
        float x = centro.x + deslocamento.x;
        float y = centro.y + deslocamento.y;

        if (usarLimites)
        {
            // Desconta meia tela para que a borda da camera pare no limite,
            // e nao o centro dela.
            float meiaAltura = cam != null ? cam.orthographicSize : 0f;
            float meiaLargura = meiaAltura * (cam != null ? cam.aspect : 1f);

            x = Mathf.Clamp(x, limiteMinimo.x + meiaLargura, limiteMaximo.x - meiaLargura);
            y = Mathf.Clamp(y, limiteMinimo.y + meiaAltura, limiteMaximo.y - meiaAltura);
        }

        // Mantem o Z da camera (normalmente -10), senao ela para de enxergar a cena.
        return new Vector3(x, y, transform.position.z);
    }

    // Desenha a caixa dos limites no Editor para facilitar o ajuste.
    private void OnDrawGizmosSelected()
    {
        if (!usarLimites)
            return;

        Gizmos.color = Color.yellow;
        Vector3 centro = (limiteMinimo + limiteMaximo) / 2f;
        Vector3 tamanho = limiteMaximo - limiteMinimo;
        Gizmos.DrawWireCube(centro, tamanho);
    }
}
