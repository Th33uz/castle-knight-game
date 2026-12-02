using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Monta as telas do jogo (HUD com coracoes, menu principal e pausa) com a
/// fonte pixel e os botoes ja ligados aos metodos.
/// </summary>
public static class UIBuilder
{
    private const string Art = "Assets/_Game/Art";
    private static readonly Vector2 ResolucaoDeReferencia = new Vector2(1920f, 1080f);

    private static readonly Color CorPainel = new Color(0.07f, 0.08f, 0.14f, 0.82f);
    private static readonly Color CorBotao = new Color(0.16f, 0.36f, 0.24f, 1f);
    private static readonly Color CorBotaoRealce = new Color(0.24f, 0.52f, 0.34f, 1f);
    private static readonly Color CorTexto = new Color(0.98f, 0.96f, 0.86f, 1f);
    // Para escrever em cima do creme dos botoes e das caixas do Kenney.
    private static readonly Color CorTextoEscuro = new Color(0.27f, 0.17f, 0.11f, 1f);
    private static readonly Color CorTitulo = new Color(1f, 0.85f, 0.3f, 1f);

    /// <summary>
    /// Camada escura das telas do menu (MODO, FASES, CONTROLES, CREDITOS, ONLINE),
    /// por cima do recorte da arte sem o logo (CriarFundoSemLogo).
    /// </summary>
    private const float OpacidadeNoMenu = 0.8f;

    /// <summary>Tom da placa do HUD: o slate do Kenney puxado para um azul-noite, quase opaco.</summary>
    private static readonly Color CorDaPlacaDoHud = new Color(0.55f, 0.6f, 0.78f, 0.94f);

    private static TMP_FontAsset fonte;
    private static TMP_FontAsset fonteTitulo;

    // Materiais com contorno (assets ao lado das fontes; ver FontBuilder).
    private static Material materialTitulo;          // Kenney Blocks dourada/branca, contorno marrom e sombra
    private static Material materialFaixa;           // Kenney Blocks creme sobre a faixa vermelha
    private static Material materialTextoContorno;   // Kenney Mini Square sobre o cenario

    // ----------------- Estruturas basicas -----------------

    /// <param name="primeiroBotao">
    /// Botao que ja nasce selecionado. Sem isso o controle nao tem por onde
    /// comecar a navegar o menu (o mouse funciona, o gamepad nao).
    /// </param>
    public static void CriarEventSystem(GameObject primeiroBotao = null)
    {
        EventSystem existente = Object.FindFirstObjectByType<EventSystem>();

        if (existente == null)
        {
            GameObject go = new GameObject("EventSystem");
            existente = go.AddComponent<EventSystem>();
            // Modulo antigo: funciona com o projeto em "Both" sem precisar de InputActions.
            StandaloneInputModule modulo = go.AddComponent<StandaloneInputModule>();
            modulo.horizontalAxis = "Horizontal";
            modulo.verticalAxis = "Vertical";
            modulo.submitButton = "Submit";
            modulo.cancelButton = "Cancel";
        }

        if (primeiroBotao != null)
        {
            SerializedObject so = new SerializedObject(existente);
            so.FindProperty("m_FirstSelected").objectReferenceValue = primeiroBotao;
            so.ApplyModifiedProperties();
        }
    }

    private static Canvas CriarCanvas(string nome)
    {
        fonte = FontBuilder.Garantir();
        fonteTitulo = FontBuilder.GarantirTitulo();
        materialTitulo = FontBuilder.MaterialComContorno(fonteTitulo, "Contorno", new Color(0.16f, 0.08f, 0.04f), 0.3f, sombra: true);
        materialFaixa = FontBuilder.MaterialComContorno(fonteTitulo, "Faixa", new Color(0.34f, 0.06f, 0.07f), 0.26f, sombra: false);
        materialTextoContorno = FontBuilder.MaterialComContorno(fonte, "Contorno", new Color(0.05f, 0.04f, 0.08f), 0.32f, sombra: true);
        UiArtGenerator.Garantir();
        UiKit.Garantir();

        GameObject go = new GameObject(nome);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;

        CanvasScaler escala = go.AddComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = ResolucaoDeReferencia;
        escala.matchWidthOrHeight = 0.5f;

        go.AddComponent<GraphicRaycaster>();
        return canvas;
    }

    // =====================================================================
    // HUD
    // =====================================================================

    public static void CriarHUD(NivelDef nivel)
    {
        Canvas canvas = CriarCanvas("Canvas HUD");

        // Tudo do jogador numa placa escura no canto de cima a esquerda. Antes os
        // icones ficavam soltos sobre o cenario e os numeros, em creme sem
        // contorno, sumiam no ceu claro da floresta.
        //
        //   [coracao][coracao][coracao][ ][ ]
        //   [gema] 12        [heroi] x3
        //    DIAMANTES        TENTATIVAS
        Vector2 cantoEsquerdo = new Vector2(0f, 1f);
        CriarPlaca(canvas.transform, "PlacaJogador", new Vector2(20f, -20f), new Vector2(440f, 206f), cantoEsquerdo).color = CorDaPlacaDoHud;

        // Cheio = coracao vermelho; vazio = so o contorno branco, que le melhor
        // sobre a placa do que o coracao preto do pack.
        Sprite cheio = Carregar(Art + "/UI/Hearts/heart.png");
        Sprite vazio = Carregar(Art + "/UI/Hearts/border.png");

        // 5 coracoes: 3 de base + ate 2 comprados na loja (a HUD esconde os que passam do maximo).
        Image[] coracoes = new Image[3 + GameManager.MaximoDeCoracoesExtras];
        for (int i = 0; i < coracoes.Length; i++)
            coracoes[i] = CriarImagem(canvas.transform, "Coracao" + i, cheio, cantoEsquerdo, new Vector2(40f + i * 78f, -36f), new Vector2(68f, 68f));

        // Diamantes (moeda)
        Sprite gema = Carregar(Art + "/SunnyLand/Items/Gem/gem-1.png");
        CriarImagem(canvas.transform, "IconeMoeda", gema, cantoEsquerdo, new Vector2(40f, -114f), new Vector2(54f, 54f));
        TMP_Text textoMoedas = NumeroDoHud(canvas.transform, "TextoMoedas", "0", new Vector2(104f, -141f));
        LegendaDoHud(canvas.transform, "LegendaMoedas", "DIAMANTES", new Vector2(40f, -186f));

        // Tentativas: o proprio heroi como icone (o quadro tem muita sobra
        // transparente, por isso o tamanho maior que o da gema).
        Sprite heroi = Carregar(Art + "/Adventurer/ComContorno/adventurer-idle-00.png");
        CriarImagem(canvas.transform, "IconeVidas", heroi, cantoEsquerdo, new Vector2(214f, -100f), new Vector2(104f, 77f));
        TMP_Text textoTentativas = NumeroDoHud(canvas.transform, "TextoTentativas", "x3", new Vector2(300f, -141f));
        LegendaDoHud(canvas.transform, "LegendaTentativas", "TENTATIVAS", new Vector2(232f, -186f));

        // Jogador 2: os coracoes dele numa placa igual no canto direito, com o
        // nome embaixo. O grupo fica desligado; a HUD liga quando o segundo heroi existe.
        GameObject grupoJogador2 = new GameObject("VidaJogador2", typeof(RectTransform));
        grupoJogador2.transform.SetParent(canvas.transform, false);
        RectTransform rectGrupo = grupoJogador2.GetComponent<RectTransform>();
        rectGrupo.anchorMin = rectGrupo.anchorMax = rectGrupo.pivot = new Vector2(1f, 1f);
        rectGrupo.anchoredPosition = Vector2.zero;
        rectGrupo.sizeDelta = Vector2.zero;

        Vector2 cantoDireito = new Vector2(1f, 1f);
        CriarPlaca(grupoJogador2.transform, "PlacaJogador2", new Vector2(-20f, -20f), new Vector2(440f, 150f), cantoDireito).color = CorDaPlacaDoHud;
        Image[] coracoesJogador2 = new Image[coracoes.Length];
        for (int i = 0; i < coracoesJogador2.Length; i++)
            coracoesJogador2[i] = CriarImagem(grupoJogador2.transform, "Coracao" + i, cheio, cantoDireito, new Vector2(-40f - i * 78f, -36f), new Vector2(68f, 68f));
        TMP_Text rotuloP2 = ComContorno(CriarTexto(grupoJogador2.transform, "RotuloP2", "JOGADOR 2  (CONTROLE)", cantoDireito, new Vector2(-40f, -116f), TextAlignmentOptions.Right, 22f, new Color(0.62f, 0.84f, 1f)));
        rotuloP2.rectTransform.sizeDelta = new Vector2(400f, 36f);
        grupoJogador2.SetActive(false);

        HUDController hud = canvas.gameObject.AddComponent<HUDController>();
        SerializedObject so = new SerializedObject(hud);
        SerializedProperty lista = so.FindProperty("imagensCoracoes");
        lista.arraySize = coracoes.Length;
        for (int i = 0; i < coracoes.Length; i++)
            lista.GetArrayElementAtIndex(i).objectReferenceValue = coracoes[i];
        SerializedProperty listaP2 = so.FindProperty("imagensCoracoesJogador2");
        listaP2.arraySize = coracoesJogador2.Length;
        for (int i = 0; i < coracoesJogador2.Length; i++)
            listaP2.GetArrayElementAtIndex(i).objectReferenceValue = coracoesJogador2[i];
        so.FindProperty("grupoJogador2").objectReferenceValue = grupoJogador2;
        so.FindProperty("rotuloJogador2").objectReferenceValue = rotuloP2;
        so.FindProperty("coracaoCheio").objectReferenceValue = cheio;
        so.FindProperty("coracaoVazio").objectReferenceValue = vazio;
        so.FindProperty("textoMoedas").objectReferenceValue = textoMoedas;
        so.FindProperty("textoTentativas").objectReferenceValue = textoTentativas;
        so.ApplyModifiedProperties();

        CriarBarraDoChefe(canvas);
        CriarPainelDePausa(canvas);
        CriarLoja(canvas);

        if (nivel != null)
        {
            CriarCartaoDeFase(canvas, nivel);

            if (nivel.cena == "Tutorial")
                CriarGuiaDoTutorial(canvas);
        }

        CriarEventSystem();
    }

    /// <summary>Numero grande do HUD (diamantes, tentativas): branco com contorno escuro.</summary>
    private static TMP_Text NumeroDoHud(Transform pai, string nome, string conteudo, Vector2 posicao)
    {
        // Kenney Mini Square, e nao a Blocks dos titulos: na Blocks os algarismos
        // viram blocos cheios e o "0" parecia um retangulo.
        TMP_Text texto = ComContorno(CriarTexto(pai, nome, conteudo, new Vector2(0f, 1f), posicao, TextAlignmentOptions.Left, 48f, Color.white));
        texto.rectTransform.pivot = new Vector2(0f, 0.5f);
        texto.rectTransform.sizeDelta = new Vector2(130f, 56f);
        return texto;
    }

    /// <summary>Legenda pequena embaixo de um contador do HUD, para ninguem ter de adivinhar o que o icone conta.</summary>
    private static void LegendaDoHud(Transform pai, string nome, string conteudo, Vector2 posicao)
    {
        TMP_Text texto = CriarTexto(pai, nome, conteudo, new Vector2(0f, 1f), posicao, TextAlignmentOptions.Left, 17f, new Color(0.78f, 0.82f, 0.92f));
        texto.rectTransform.pivot = new Vector2(0f, 0.5f);
        texto.rectTransform.sizeDelta = new Vector2(190f, 26f);
    }

    /// <summary>Canto inferior direito da cutscene: keycap ESPACO + "PULAR".</summary>
    public static Canvas CriarAvisoDePular()
    {
        Canvas canvas = CriarCanvas("Canvas Cutscene");

        GameObject grupo = new GameObject("AvisoPular", typeof(RectTransform));
        grupo.transform.SetParent(canvas.transform, false);
        RectTransform rect = grupo.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(1f, 0f);
        rect.anchoredPosition = new Vector2(-50f, 50f);
        rect.sizeDelta = new Vector2(420f, 90f);

        // Keycap que troca sozinho entre ESPACO (teclado) e A (controle).
        GameObject tecla = CriarTeclaAjustavel(grupo.transform, new Vector2(-130f, 0f));

        TMP_Text rotulo = CriarTexto(grupo.transform, "Rotulo", "PULAR",
            new Vector2(0.5f, 0.5f), new Vector2(60f, 0f), TextAlignmentOptions.Left, 26f, new Color(1f, 1f, 1f, 0.85f));
        rotulo.rectTransform.pivot = new Vector2(0f, 0.5f);
        rotulo.rectTransform.sizeDelta = new Vector2(200f, 60f);

        CriarEventSystem();
        return canvas;
    }

    /// <summary>
    /// Fim da cutscene de abertura: "quer fazer o tutorial?", com SIM (tutorial)
    /// e NAO (direto para a Fase 1). Volta desativado; o CutsceneIntro liga.
    /// </summary>
    public static GameObject CriarEscolhaDeTutorial(CutsceneIntro intro)
    {
        Canvas canvas = CriarCanvas("Canvas Escolha");

        // Mesma cara da selecao de fases: a ilustracao do menu ao fundo, um
        // escurecimento por cima e dois cartoes grandes com icone, em vez de uma
        // caixa com botoes soltos no preto.
        GameObject painel = CriarPainelTransparente(canvas.transform, "PainelEscolha");
        // Mesmo fundo das telas do menu: o pedaco de baixo da arte, sem o logo.
        CriarFundoSemLogo(painel.transform);
        GameObject escurece = CriarPainelTransparente(painel.transform, "Escurece");
        Object.DestroyImmediate(escurece.GetComponent<FocoDeMenu>());   // so o painel de fora guarda o foco
        escurece.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.05f, OpacidadeNoMenu);

        CriarFaixa(painel.transform, "QUER FAZER O TUTORIAL?", new Vector2(0.5f, 1f), new Vector2(0f, -120f));

        // Os dois caminhos como cartoes de fase, com o mesmo icone que eles tem
        // na selecao de fases (a placa do tutorial e a arvore da floresta).
        NivelDef tutorial = LevelDesigns.PorNome("Tutorial");
        NivelDef fase1 = LevelDesigns.PorNome("Fase1");

        var cartaoSim = new NivelDef
        {
            cena = "EscolhaTutorial", titulo = "SIM", subtitulo = "APRENDA A JOGAR",
            icone = tutorial != null ? tutorial.icone : null
        };
        var cartaoNao = new NivelDef
        {
            cena = "EscolhaFase1", titulo = "NÃO", subtitulo = "DIRETO PARA A FASE 1",
            icone = fase1 != null ? fase1.icone : null
        };

        Button sim = CriarCartaoDeSelecao(painel.transform, cartaoSim, new Vector2(-190f, -20f));
        Button nao = CriarCartaoDeSelecao(painel.transform, cartaoNao, new Vector2(190f, -20f));

        ComContorno(CriarTexto(painel.transform, "Dica", "SETAS PARA ESCOLHER   -   ENTER OU A PARA CONFIRMAR", new Vector2(0.5f, 0f), new Vector2(0f, 60f), TextAlignmentOptions.Center, 20f, new Color(1f, 1f, 1f, 0.85f)))
            .rectTransform.sizeDelta = new Vector2(1200f, 40f);

        UnityEventTools.AddPersistentListener(sim.onClick, intro.IrParaTutorial);
        UnityEventTools.AddPersistentListener(nao.onClick, intro.IrParaPrimeiraFase);
        LigarNavegacao(new[] { sim, nao }, vertical: false);

        // O foco cai no SIM quando a tela abre, para o controle responder na hora.
        SerializedObject foco = new SerializedObject(painel.GetComponent<FocoDeMenu>());
        foco.FindProperty("botaoPadrao").objectReferenceValue = sim;
        foco.ApplyModifiedProperties();

        CriarEventSystem(sim.gameObject);
        painel.SetActive(false);
        return painel;
    }

    /// <summary>Fim da cutscene final: "CONTINUA..." sobre preto, antes de voltar ao menu.</summary>
    public static GameObject CriarTelaContinua()
    {
        Canvas canvas = CriarCanvas("Canvas Continua");
        GameObject painel = CriarPainelTransparente(canvas.transform, "PainelContinua");
        Image fundo = painel.AddComponent<Image>();
        fundo.color = Color.black;

        FonteDeCabecalho(CriarTexto(painel.transform, "Titulo", "CONTINUA...", new Vector2(0.5f, 0.5f), new Vector2(0f, 20f), TextAlignmentOptions.Center, 64f, CorTitulo))
            .rectTransform.sizeDelta = new Vector2(1200f, 120f);
        CriarTexto(painel.transform, "Rodape", "OBRIGADO POR JOGAR", new Vector2(0.5f, 0.5f), new Vector2(0f, -70f), TextAlignmentOptions.Center, 22f, new Color(1f, 1f, 1f, 0.75f))
            .rectTransform.sizeDelta = new Vector2(1200f, 50f);

        painel.SetActive(false);
        return painel;
    }

    /// <summary>Tela da loja: saldo, tres itens com icone/descricao/preco e botao de compra.</summary>
    private static void CriarLoja(Canvas canvas)
    {
        GameObject painel = CriarPainelEscuro(canvas.transform, "PainelLoja");
        GameObject caixa = CriarCaixa(painel.transform, "Caixa", new Vector2(1000f, 720f));

        CriarFaixa(caixa.transform, "LOJA DO RAPOSO", new Vector2(0.5f, 1f), new Vector2(0f, 0f));

        // Saldo: diamante + numero, no canto superior direito da caixa.
        CriarImagem(caixa.transform, "IconeSaldo", Carregar(Art + "/SunnyLand/Items/Gem/gem-1.png"), new Vector2(1f, 1f), new Vector2(-150f, -110f), new Vector2(52f, 52f));
        TMP_Text saldo = FonteDeCabecalho(CriarTexto(caixa.transform, "Saldo", "0", new Vector2(1f, 1f), new Vector2(-40f, -110f), TextAlignmentOptions.Right, 38f, Color.white));
        saldo.rectTransform.sizeDelta = new Vector2(100f, 60f);

        string[] icones =
        {
            Art + "/SunnyLand/Items/Cherry/cherry-1.png",
            Art + "/Adventurer/ComContorno/adventurer-idle-00.png",
            Art + "/UI/Hearts/heart.png",
        };

        Button[] botoes = new Button[ShopUI.Itens.Length];
        TMP_Text[] status = new TMP_Text[ShopUI.Itens.Length];

        for (int i = 0; i < ShopUI.Itens.Length; i++)
        {
            ShopUI.ItemDaLoja item = ShopUI.Itens[i];
            float y = 80f - i * 130f;

            // Cada item numa moldura propria, para as tres linhas nao virarem um
            // bloco so. A mesma moldura do foco, sem tingir: ela e vazada, entao
            // desenha so o contorno e deixa a madeira da caixa aparecer dentro.
            Image faixa = CriarImagem(caixa.transform, "Faixa" + i, null, new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(900f, 118f));
            faixa.color = new Color(0f, 0f, 0f, 0.22f);

            Image borda = CriarImagem(caixa.transform, "Borda" + i, Carregar(UiKit.Moldura), new Vector2(0.5f, 0.5f), new Vector2(0f, y), new Vector2(900f, 118f));
            borda.type = Image.Type.Sliced;
            borda.pixelsPerUnitMultiplier = 3.4f;
            borda.raycastTarget = false;

            CriarImagem(caixa.transform, "Icone" + i, Carregar(icones[i]), new Vector2(0.5f, 0.5f), new Vector2(-390f, y), new Vector2(84f, 84f));

            TMP_Text nome = CriarTexto(caixa.transform, "Nome" + i, item.nome, new Vector2(0.5f, 0.5f), new Vector2(-330f, y + 20f), TextAlignmentOptions.Left, 26f, CorTitulo);
            nome.rectTransform.pivot = new Vector2(0f, 0.5f);
            nome.rectTransform.sizeDelta = new Vector2(420f, 40f);

            TMP_Text descricao = CriarTexto(caixa.transform, "Descricao" + i, item.descricao, new Vector2(0.5f, 0.5f), new Vector2(-330f, y - 18f), TextAlignmentOptions.Left, 18f, new Color(0.8f, 0.8f, 0.85f));
            descricao.rectTransform.pivot = new Vector2(0f, 0.5f);
            descricao.rectTransform.sizeDelta = new Vector2(420f, 40f);

            CriarImagem(caixa.transform, "IconePreco" + i, Carregar(Art + "/SunnyLand/Items/Gem/gem-1.png"), new Vector2(0.5f, 0.5f), new Vector2(120f, y), new Vector2(40f, 40f));
            TMP_Text preco = CriarTexto(caixa.transform, "Preco" + i, item.preco.ToString(), new Vector2(0.5f, 0.5f), new Vector2(150f, y), TextAlignmentOptions.Left, 30f);
            preco.rectTransform.pivot = new Vector2(0f, 0.5f);
            preco.rectTransform.sizeDelta = new Vector2(100f, 50f);

            // Botao pequeno, com rotulo FIXO. Antes o motivo de nao poder comprar
            // era escrito por cima deste texto, mas o botao tem duas camadas (o
            // texto e o brilho atras dele) e so uma era trocada: "FALTAM 20"
            // aparecia embaralhado com o "COMPRAR [1]" que ficou embaixo.
            Button botao = CriarBotao(caixa.transform, "BotaoComprar" + i, "COMPRAR  [" + (i + 1) + "]", new Vector2(330f, y + 18f));
            RedimensionarBotao(botao, new Vector2(240f, 58f), 19f);
            LigarAtalho(botao, "COMPRAR", RotuloDeAtalho.Atalho.Comprar, i);

            // O motivo agora vive fora do botao, logo abaixo dele.
            TMP_Text aviso = CriarTexto(caixa.transform, "Status" + i, "", new Vector2(0.5f, 0.5f),
                new Vector2(330f, y - 32f), TextAlignmentOptions.Center, 18f, new Color(1f, 0.62f, 0.45f));
            aviso.rectTransform.sizeDelta = new Vector2(260f, 32f);

            botoes[i] = botao;
            status[i] = aviso;
        }

        Button fechar = CriarBotao(caixa.transform, "BotaoFechar", "FECHAR", new Vector2(0f, -305f));
        LigarAtalho(fechar, "FECHAR");

        ShopUI loja = canvas.gameObject.AddComponent<ShopUI>();
        SerializedObject so = new SerializedObject(loja);
        so.FindProperty("raiz").objectReferenceValue = painel;
        so.FindProperty("textoSaldo").objectReferenceValue = saldo;

        SerializedProperty listaBotoes = so.FindProperty("botoesComprar");
        SerializedProperty listaStatus = so.FindProperty("textosStatus");
        listaBotoes.arraySize = botoes.Length;
        listaStatus.arraySize = status.Length;
        for (int i = 0; i < botoes.Length; i++)
        {
            listaBotoes.GetArrayElementAtIndex(i).objectReferenceValue = botoes[i];
            listaStatus.GetArrayElementAtIndex(i).objectReferenceValue = status[i];
            UnityEventTools.AddIntPersistentListener(botoes[i].onClick, loja.Comprar, i);
        }
        so.ApplyModifiedProperties();

        UnityEventTools.AddPersistentListener(fechar.onClick, loja.Fechar);

        // Na loja o controle anda entre os tres itens e o botao de fechar.
        Button[] navegaveis = new Button[botoes.Length + 1];
        botoes.CopyTo(navegaveis, 0);
        navegaveis[botoes.Length] = fechar;
        LigarNavegacao(navegaveis, vertical: true);

        painel.SetActive(false);
    }

    /// <summary>"FASE 1 - FLORESTA" com o sprite do bioma; congela o jogo por alguns segundos.</summary>
    private static void CriarCartaoDeFase(Canvas canvas, NivelDef nivel)
    {
        GameObject raiz = CriarPainelTransparente(canvas.transform, "CartaoDeFase");
        Image fundo = raiz.AddComponent<Image>();
        fundo.color = new Color(0.03f, 0.04f, 0.08f, 0.88f);
        CanvasGroup grupo = raiz.AddComponent<CanvasGroup>();

        Sprite icone = string.IsNullOrEmpty(nivel.icone) ? null : Carregar(nivel.icone);
        Image imagem = CriarImagem(raiz.transform, "Icone", icone, new Vector2(0.5f, 0.5f), new Vector2(0f, 120f), new Vector2(320f, 320f));

        // Cartao de abertura na Press Start 2P: sao tres textos curtos e grandes,
        // exatamente onde ela rende. A Kenney Pixel Square, boa para texto
        // corrido, fica chapada neste tamanho.
        TMP_Text titulo = FonteDeCabecalho(CriarTexto(raiz.transform, "Titulo", nivel.titulo, new Vector2(0.5f, 0.5f), new Vector2(0f, -120f), TextAlignmentOptions.Center, 64f, CorTitulo));
        titulo.rectTransform.sizeDelta = new Vector2(1400f, 110f);

        TMP_Text subtitulo = FonteDeCabecalho(CriarTexto(raiz.transform, "Subtitulo", nivel.subtitulo, new Vector2(0.5f, 0.5f), new Vector2(0f, -215f), TextAlignmentOptions.Center, 34f));
        subtitulo.rectTransform.sizeDelta = new Vector2(1400f, 80f);

        FonteDeCabecalho(CriarTexto(raiz.transform, "Dica", "APERTE QUALQUER TECLA", new Vector2(0.5f, 0f), new Vector2(0f, 60f), TextAlignmentOptions.Center, 18f, new Color(0.72f, 0.70f, 0.66f)));

        LevelIntroCard cartao = canvas.gameObject.AddComponent<LevelIntroCard>();
        SerializedObject so = new SerializedObject(cartao);
        so.FindProperty("titulo").stringValue = nivel.titulo;
        so.FindProperty("subtitulo").stringValue = nivel.subtitulo;
        so.FindProperty("sprite").objectReferenceValue = icone;
        so.FindProperty("raiz").objectReferenceValue = raiz;
        so.FindProperty("grupo").objectReferenceValue = grupo;
        so.FindProperty("textoTitulo").objectReferenceValue = titulo;
        so.FindProperty("textoSubtitulo").objectReferenceValue = subtitulo;
        so.FindProperty("imagem").objectReferenceValue = imagem;
        so.ApplyModifiedProperties();
    }

    /// <summary>
    /// Balao de fala do tutorial (sprite 9-slice gerado + setinha), posicionado
    /// pelo TutorialGuide acima do jogador. O pivo fica na ponta da seta.
    /// </summary>
    private static void CriarGuiaDoTutorial(Canvas canvas)
    {
        UiArtGenerator.Garantir();
        UiKit.Garantir();
        Color corDoTexto = new Color(0.23f, 0.16f, 0.10f);

        GameObject balao = new GameObject("BalaoTutorial", typeof(RectTransform));
        balao.transform.SetParent(canvas.transform, false);
        RectTransform rect = balao.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = new Vector2(0.5f, 0.5f);
        rect.pivot = new Vector2(0.5f, 0f);
        rect.sizeDelta = new Vector2(860f, 100f);

        // Setinha: ocupa os 22 px de baixo; a caixa fica em cima dela.
        Image seta = CriarImagem(balao.transform, "Seta", Carregar(UiArtGenerator.CaminhoSeta),
            new Vector2(0.5f, 0f), new Vector2(0f, 0f), new Vector2(36f, 26f));
        seta.preserveAspect = false;

        GameObject caixa = new GameObject("Caixa", typeof(RectTransform));
        caixa.transform.SetParent(balao.transform, false);
        Image fundo = caixa.AddComponent<Image>();
        // Mesma familia da caixa do menu, na versao clara: o balao passa a ter os
        // cantos de metal em vez do retangulo creme liso que eu tinha gerado.
        fundo.sprite = Carregar(UiKit.Balao);
        fundo.type = Image.Type.Sliced;
        fundo.pixelsPerUnitMultiplier = 2.6f;
        fundo.raycastTarget = false;
        RectTransform rc = caixa.GetComponent<RectTransform>();
        rc.anchorMin = new Vector2(0f, 0f);
        rc.anchorMax = new Vector2(1f, 1f);
        rc.offsetMin = new Vector2(0f, 22f);
        rc.offsetMax = new Vector2(0f, 0f);

        TMP_Text texto = CriarTexto(caixa.transform, "Texto", "", new Vector2(0.5f, 0.5f), new Vector2(0f, 2f), TextAlignmentOptions.Center, 26f, corDoTexto);
        texto.rectTransform.sizeDelta = new Vector2(800f, 70f);

        TutorialGuide guia = canvas.gameObject.AddComponent<TutorialGuide>();
        SerializedObject so = new SerializedObject(guia);
        so.FindProperty("balao").objectReferenceValue = rect;
        so.FindProperty("texto").objectReferenceValue = texto;
        so.FindProperty("camadaDaBarreira").intValue = LayerMask.NameToLayer("Ground");
        so.ApplyModifiedProperties();

        balao.SetActive(false);
    }

    /// <summary>Barra de vida do chefe no topo da tela; comeca escondida.</summary>
    private static void CriarBarraDoChefe(Canvas canvas)
    {
        GameObject raiz = new GameObject("BarraDoChefe", typeof(RectTransform));
        raiz.transform.SetParent(canvas.transform, false);
        RectTransform rect = raiz.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 1f);
        rect.anchoredPosition = new Vector2(0f, -30f);
        rect.sizeDelta = new Vector2(640f, 170f);

        TMP_Text nome = FonteDeCabecalho(CriarTexto(raiz.transform, "Nome", "CHEFE", new Vector2(0.5f, 1f), new Vector2(0f, 0f), TextAlignmentOptions.Center, 34f, CorTitulo));

        // Montada em pecas separadas. Antes eram dois sprites do pack de
        // coracoes: o health_bar_decoration, porem, NAO e uma moldura vazada -
        // e o trilho preto ja com o coracao embutido. Desenhado por cima, ele
        // tapava a barra vermelha inteira, e esticar 64x17 ate 512x104 ainda
        // deformava o coracao, que saia enorme e achatado.
        const float larguraDaBarra = 500f;
        const float alturaDaBarra = 42f;
        const float centroDaBarra = 34f;   // deslocada para abrir espaco ao coracao

        // Coracao com a proporcao original (17x17, quadrado).
        CriarImagem(raiz.transform, "Icone", Carregar(Art + "/UI/Hearts/heart.png"),
            new Vector2(0.5f, 1f), new Vector2(-282f, -62f), new Vector2(54f, 54f));

        Image trilho = CriarImagem(raiz.transform, "Trilho", Carregar(UiKit.BarraMeio),
            new Vector2(0.5f, 1f), new Vector2(centroDaBarra, -62f), new Vector2(larguraDaBarra, alturaDaBarra));
        trilho.color = new Color(0.12f, 0.10f, 0.15f);
        trilho.preserveAspect = false;

        // Por ULTIMO, para ficar na frente do trilho. O segmento do meio da barra
        // e uniforme na horizontal, entao estica sem deformar.
        Image preenchimento = CriarImagem(raiz.transform, "Preenchimento", Carregar(UiKit.BarraMeio),
            new Vector2(0.5f, 1f), new Vector2(centroDaBarra, -62f), new Vector2(larguraDaBarra, alturaDaBarra));
        preenchimento.preserveAspect = false;
        preenchimento.color = new Color(1f, 0.62f, 0.58f);   // encorpa o vermelho do pack
        preenchimento.type = Image.Type.Filled;
        preenchimento.fillMethod = Image.FillMethod.Horizontal;
        preenchimento.fillOrigin = (int)Image.OriginHorizontal.Left;

        BossHealthBar barra = canvas.gameObject.AddComponent<BossHealthBar>();
        SerializedObject so = new SerializedObject(barra);
        so.FindProperty("raiz").objectReferenceValue = raiz;
        so.FindProperty("preenchimento").objectReferenceValue = preenchimento;
        so.FindProperty("textoNome").objectReferenceValue = nome;
        so.ApplyModifiedProperties();

        raiz.SetActive(false);
    }

    private static void CriarPainelDePausa(Canvas canvas)
    {
        PauseMenu pausa = canvas.gameObject.AddComponent<PauseMenu>();

        GameObject painel = CriarPainelEscuro(canvas.transform, "PainelPausa");
        // 640 de altura para caber o quarto botao (MUSICA): titulo no topo e os
        // botoes de 95 em 95, de 60 ate -225 (o ultimo termina em -265).
        GameObject caixa = CriarCaixa(painel.transform, "Caixa", new Vector2(700f, 640f));

        CriarFaixa(caixa.transform, "PAUSA", new Vector2(0.5f, 1f), new Vector2(0f, 0f));

        Button continuar = CriarBotao(caixa.transform, "BotaoContinuar", "CONTINUAR", new Vector2(0f, 60f));
        Button reiniciar = CriarBotao(caixa.transform, "BotaoReiniciar", "REINICIAR", new Vector2(0f, -35f));
        Button musica = CriarBotaoDeMusica(caixa.transform, new Vector2(0f, -130f));
        Button menu = CriarBotao(caixa.transform, "BotaoMenu", "MENU", new Vector2(0f, -225f));

        UnityEventTools.AddPersistentListener(continuar.onClick, pausa.Continuar);
        UnityEventTools.AddPersistentListener(reiniciar.onClick, pausa.ReiniciarFase);
        UnityEventTools.AddPersistentListener(menu.onClick, pausa.VoltarAoMenu);

        LigarNavegacao(new[] { continuar, reiniciar, musica, menu }, vertical: true);

        SerializedObject so = new SerializedObject(pausa);
        so.FindProperty("painelPausa").objectReferenceValue = painel;
        so.FindProperty("primeiroBotao").objectReferenceValue = continuar.gameObject;
        so.ApplyModifiedProperties();

        painel.SetActive(false);
    }

    // =====================================================================
    // Menu principal
    // =====================================================================

    public static void CriarMenuPrincipal()
    {
        Canvas canvas = CriarCanvas("Canvas Menu");
        MainMenuController controlador = canvas.gameObject.AddComponent<MainMenuController>();

        CriarFundoDoMenu(canvas.transform);

        // ===== Painel principal: so a coluna de botoes. O titulo nao e texto -
        // "CASTLE KNIGHT" ja vem desenhado na arte de fundo.
        GameObject principal = CriarPainelTransparente(canvas.transform, "PainelPrincipal");

        // A coluna fica a esquerda de proposito: centralizada, ela tapava o
        // cavaleiro e o gato, que estao a direita da ilustracao. Sao cinco botoes:
        // o "1 JOGADOR" e o ONLINE sairam daqui e viraram a tela de modo do JOGAR.
        const float x = -430f;
        const float espacoEntreBotoes = 92f;
        const float y0 = 30f;

        Button jogar = CriarBotao(principal.transform, "BotaoJogar", "JOGAR", new Vector2(x, y0));
        Button fases = CriarBotao(principal.transform, "BotaoFases", "FASES", new Vector2(x, y0 - espacoEntreBotoes));
        Button controles = CriarBotao(principal.transform, "BotaoControles", "CONTROLES", new Vector2(x, y0 - espacoEntreBotoes * 2));
        Button creditos = CriarBotao(principal.transform, "BotaoCreditos", "CRÉDITOS", new Vector2(x, y0 - espacoEntreBotoes * 3));
        Button sair = CriarBotao(principal.transform, "BotaoSair", "SAIR", new Vector2(x, y0 - espacoEntreBotoes * 4));

        foreach (Button b in new[] { jogar, fases, controles, creditos, sair })
            RedimensionarBotao(b, new Vector2(400f, 74f), 32f);

        // MUSICA: SIM/NAO no canto de cima a direita, fora da coluna. Criado
        // depois dos outros de proposito: o foco inicial vai para o primeiro
        // botao do painel, o JOGAR.
        Button musica = CriarBotaoDeMusica(principal.transform, Vector2.zero);
        RedimensionarBotao(musica, new Vector2(320f, 60f), 24f);
        RectTransform cantoDaMusica = musica.GetComponent<RectTransform>();
        cantoDaMusica.anchorMin = cantoDaMusica.anchorMax = cantoDaMusica.pivot = new Vector2(1f, 1f);
        cantoDaMusica.anchoredPosition = new Vector2(-36f, -36f);

        // ===== JOGAR -> "COMO VOCE QUER JOGAR?": tres cartoes, um por modo.
        GameObject painelModo = CriarPainelDoMenu(canvas.transform, "PainelModo");
        CriarFaixa(painelModo.transform, "COMO VOCÊ QUER JOGAR?", new Vector2(0.5f, 1f), new Vector2(0f, -120f));

        string heroi = Art + "/Adventurer/ComContorno/adventurer-idle-00.png";
        Button cartaoSozinho = CriarCartaoDeSelecao(painelModo.transform,
            new NivelDef { cena = "Sozinho", titulo = "1 JOGADOR", subtitulo = "TECLADO OU CONTROLE", icone = heroi }, new Vector2(-380f, 0f));
        Button cartaoDois = CriarCartaoDeSelecao(painelModo.transform,
            new NivelDef { cena = "EmDois", titulo = "2 JOGADORES", subtitulo = "MESMO PC: UM NO TECLADO, OUTRO NO CONTROLE", icone = heroi }, new Vector2(0f, 0f));
        Button cartaoOnline = CriarCartaoDeSelecao(painelModo.transform,
            new NivelDef { cena = "Online", titulo = "ONLINE", subtitulo = "CADA UM NO SEU COMPUTADOR", icone = UiKit.IconeOnline }, new Vector2(380f, 0f));
        DuplicarHeroiNoCartao(cartaoDois);
        PintarIconeDoCartao(cartaoOnline, new Color(1f, 0.85f, 0.35f));

        Button voltarModo = CriarBotao(painelModo.transform, "BotaoVoltar", "VOLTAR", new Vector2(0f, -360f));
        RedimensionarBotao(voltarModo, new Vector2(300f, 74f), 30f);

        // ===== ONLINE: duas vagas (voce e o parceiro), o estado da conexao e o
        // que fazer agora. Quem atualiza e o TelaOnline, lendo a RedeOnline.
        GameObject painelOnline = CriarPainelDoMenu(canvas.transform, "PainelOnline");
        GameObject caixaOnline = CriarCaixa(painelOnline.transform, "Caixa", new Vector2(1160f, 780f));
        CriarFaixa(caixaOnline.transform, "JOGAR ONLINE", new Vector2(0.5f, 1f), new Vector2(0f, 0f));

        TMP_Text explicacao = CriarTexto(caixaOnline.transform, "Explicacao",
            "OS DOIS ABREM O JOGO E APERTAM ONLINE: O JOGO JUNTA VOCÊS NUMA SALA.",
            new Vector2(0.5f, 1f), new Vector2(0f, -100f), TextAlignmentOptions.Center, 22f, new Color(0.9f, 0.86f, 0.76f));
        explicacao.rectTransform.sizeDelta = new Vector2(1060f, 40f);

        Sprite spriteHeroi = Carregar(heroi);
        CriarVagaOnline(caixaOnline.transform, "VagaVoce", new Vector2(-260f, 70f), spriteHeroi, Color.white, "VOCÊ", out _, out TMP_Text papelLocal);
        CriarVagaOnline(caixaOnline.transform, "VagaParceiro", new Vector2(260f, 70f), spriteHeroi, new Color(0f, 0f, 0f, 0.6f), "PARCEIRO", out Image heroiParceiro, out TMP_Text estadoParceiro);
        FonteDeCabecalho(CriarTexto(caixaOnline.transform, "Mais", "+", new Vector2(0.5f, 0.5f), new Vector2(0f, 80f), TextAlignmentOptions.Center, 64f, CorTitulo))
            .rectTransform.sizeDelta = new Vector2(80f, 80f);

        // Linha da conexao: icone (controle com ondas / cortado) + estado colorido.
        Image iconeConexao = CriarImagem(caixaOnline.transform, "IconeConexao", Carregar(UiKit.IconeOnline), new Vector2(0.5f, 0.5f), new Vector2(-150f, -138f), new Vector2(56f, 56f));
        TMP_Text textoConexao = FonteDeCabecalho(CriarTexto(caixaOnline.transform, "TextoConexao", "CONECTANDO...", new Vector2(0.5f, 0.5f), new Vector2(-110f, -138f), TextAlignmentOptions.Left, 30f));
        textoConexao.rectTransform.pivot = new Vector2(0f, 0.5f);
        textoConexao.rectTransform.sizeDelta = new Vector2(460f, 50f);

        TMP_Text instrucao = CriarTexto(caixaOnline.transform, "Instrucao", "", new Vector2(0.5f, 0.5f), new Vector2(0f, -212f), TextAlignmentOptions.Center, 24f);
        instrucao.rectTransform.sizeDelta = new Vector2(1040f, 76f);
        instrucao.enableAutoSizing = true;
        instrucao.fontSizeMin = 16f;
        instrucao.fontSizeMax = 24f;
        ComContorno(instrucao);

        Button comecarOnline = CriarBotao(caixaOnline.transform, "BotaoComecar", "COMEÇAR", new Vector2(-210f, -310f));
        Button voltarOnline = CriarBotao(caixaOnline.transform, "BotaoVoltar", "VOLTAR", new Vector2(210f, -310f));
        foreach (Button b in new[] { comecarOnline, voltarOnline })
            RedimensionarBotao(b, new Vector2(360f, 76f), 30f);
        comecarOnline.interactable = false;

        TelaOnline tela = painelOnline.AddComponent<TelaOnline>();
        SerializedObject soTela = new SerializedObject(tela);
        soTela.FindProperty("papelLocal").objectReferenceValue = papelLocal;
        soTela.FindProperty("heroiDoParceiro").objectReferenceValue = heroiParceiro;
        soTela.FindProperty("estadoDoParceiro").objectReferenceValue = estadoParceiro;
        soTela.FindProperty("iconeDaConexao").objectReferenceValue = iconeConexao;
        soTela.FindProperty("spriteConectado").objectReferenceValue = Carregar(UiKit.IconeOnline);
        soTela.FindProperty("spriteDesconectado").objectReferenceValue = Carregar(UiKit.IconeOffline);
        soTela.FindProperty("textoDaConexao").objectReferenceValue = textoConexao;
        soTela.FindProperty("instrucao").objectReferenceValue = instrucao;
        soTela.FindProperty("botaoComecar").objectReferenceValue = comecarOnline;
        soTela.ApplyModifiedProperties();

        // ===== Selecao de fases: um cartao por fase, com o sprite do bioma.
        GameObject painelFases = CriarPainelDoMenu(canvas.transform, "PainelFases");
        CriarFaixa(painelFases.transform, "ESCOLHA A FASE", new Vector2(0.5f, 1f), new Vector2(0f, -120f));

        List<NivelDef> niveis = LevelDesigns.Todas();
        float passo = 340f;
        float x0 = -(niveis.Count - 1) * passo / 2f;
        var botoesDeFase = new List<(Button botao, string cena)>();

        for (int i = 0; i < niveis.Count; i++)
        {
            NivelDef n = niveis[i];
            Button cartao = CriarCartaoDeSelecao(painelFases.transform, n, new Vector2(x0 + i * passo, 0f));
            botoesDeFase.Add((cartao, n.cena));
        }

        // Embaixo dos cartoes: quantos jogam, a vida cheia e o VOLTAR.
        Button jogadoresFases = CriarBotao(painelFases.transform, "BotaoJogadores", "JOGADORES: 1", new Vector2(-450f, -360f));
        Button coracoesFases = CriarBotao(painelFases.transform, "BotaoCoracoes", "CORAÇÕES: NORMAL (3)", new Vector2(0f, -360f));
        Button voltarFases = CriarBotao(painelFases.transform, "BotaoVoltar", "VOLTAR", new Vector2(440f, -360f));
        RedimensionarBotao(jogadoresFases, new Vector2(340f, 74f), 26f);
        RedimensionarBotao(coracoesFases, new Vector2(470f, 74f), 26f);
        RedimensionarBotao(voltarFases, new Vector2(280f, 74f), 30f);

        // ===== Controles: teclas desenhadas como keycaps, uma linha por acao.
        GameObject painelControles = CriarPainelDoMenu(canvas.transform, "PainelControles");
        // Caixa de 800 de altura: faixa na borda de cima (ate y=352), cabecalhos
        // (262), cinco linhas de 84 em 84 (196 a -140, icones de 72), legenda dos
        // itens (-214 e -266) e o VOLTAR (-348, ate -388).
        GameObject caixaControles = CriarCaixa(painelControles.transform, "Caixa", new Vector2(1000f, 800f));
        CriarFaixa(caixaControles.transform, "CONTROLES", new Vector2(0.5f, 1f), new Vector2(0f, 0f));

        // Tres colunas: teclado | controle | o que faz.
        const float xTeclas = -420f;
        const float xControle = -60f;
        const float xRotulo = 60f;

        CriarTexto(caixaControles.transform, "CabecalhoTeclado", "TECLADO", new Vector2(0.5f, 0.5f), new Vector2(xTeclas + 60f, 262f), TextAlignmentOptions.Center, 20f, new Color(0.85f, 0.8f, 0.7f));
        CriarTexto(caixaControles.transform, "CabecalhoControle", "CONTROLE", new Vector2(0.5f, 0.5f), new Vector2(xControle, 262f), TextAlignmentOptions.Center, 20f, new Color(0.85f, 0.8f, 0.7f));

        // Andar: setas, A / D e o analogico
        float y = 196f;
        CriarIcone(caixaControles.transform, "SetaEsq", UiKit.TeclaSetaEsq, new Vector2(xTeclas, y));
        CriarIcone(caixaControles.transform, "SetaDir", UiKit.TeclaSetaDir, new Vector2(xTeclas + 78f, y));
        CriarIcone(caixaControles.transform, "TeclaA", UiKit.TeclaA, new Vector2(xTeclas + 176f, y));
        CriarIcone(caixaControles.transform, "TeclaD", UiKit.TeclaD, new Vector2(xTeclas + 254f, y));
        CriarIcone(caixaControles.transform, "Analogico", UiKit.Analogico, new Vector2(xControle - 40f, y));
        CriarIcone(caixaControles.transform, "Direcional", UiKit.Direcional, new Vector2(xControle + 40f, y));
        CriarRotulo(caixaControles.transform, "ANDAR", new Vector2(xRotulo, y));

        y = 112f;
        CriarIcone(caixaControles.transform, "TeclaEspaco", UiKit.TeclaEspaco, new Vector2(xTeclas, y));
        CriarIcone(caixaControles.transform, "BotaoA", UiKit.BotaoA, new Vector2(xControle, y));
        CriarRotulo(caixaControles.transform, "PULAR  (DE NOVO NO AR: PULO DUPLO)", new Vector2(xRotulo, y), 22f);

        y = 28f;
        CriarIcone(caixaControles.transform, "TeclaL", UiKit.TeclaL, new Vector2(xTeclas, y));
        CriarIcone(caixaControles.transform, "BotaoB", UiKit.BotaoB, new Vector2(xControle, y));
        CriarRotulo(caixaControles.transform, "GOLPE DE ESPADA", new Vector2(xRotulo, y));

        y = -56f;
        CriarIcone(caixaControles.transform, "TeclaE", UiKit.TeclaE, new Vector2(xTeclas, y));
        CriarIcone(caixaControles.transform, "BotaoY", UiKit.BotaoY, new Vector2(xControle, y));
        CriarRotulo(caixaControles.transform, "FALAR COM A LOJA", new Vector2(xRotulo, y));

        y = -140f;
        CriarIcone(caixaControles.transform, "TeclaEsc", UiKit.TeclaEsc, new Vector2(xTeclas, y));
        CriarIcone(caixaControles.transform, "BotaoStart", UiKit.BotaoStart, new Vector2(xControle, y));
        CriarRotulo(caixaControles.transform, "PAUSAR   (M: MÚSICA)", new Vector2(xRotulo, y));

        // Legenda dos itens, com os proprios sprites.
        y = -214f;
        CriarImagem(caixaControles.transform, "IconeGema", Carregar(Art + "/SunnyLand/Items/Gem/gem-1.png"), new Vector2(0.5f, 0.5f), new Vector2(xTeclas + 20f, y), new Vector2(52f, 52f));
        CriarRotulo(caixaControles.transform, "DIAMANTE = MOEDA DA LOJA  (50 = VIDA EXTRA)", new Vector2(xTeclas + 60f, y), 20f);
        y = -266f;
        CriarImagem(caixaControles.transform, "IconeCereja", Carregar(Art + "/SunnyLand/Items/Cherry/cherry-1.png"), new Vector2(0.5f, 0.5f), new Vector2(xTeclas + 20f, y), new Vector2(52f, 52f));
        CriarRotulo(caixaControles.transform, "FRUTA = CURA 1 CORAÇÃO  (SÓ SE FERIDO)", new Vector2(xTeclas + 60f, y), 20f);

        Button voltar1 = CriarBotao(caixaControles.transform, "BotaoVoltar", "VOLTAR", new Vector2(0f, -348f));
        RedimensionarBotao(voltar1, new Vector2(300f, 74f), 30f);

        // ===== Creditos. Caixa de 800: faixa na borda de cima, bloco de texto de
        // 270 a -250 (o tamanho automatico segura se a lista crescer) e o VOLTAR.
        GameObject painelCreditos = CriarPainelDoMenu(canvas.transform, "PainelCreditos");
        GameObject caixaCreditos = CriarCaixa(painelCreditos.transform, "Caixa", new Vector2(1100f, 800f));
        CriarFaixa(caixaCreditos.transform, "CRÉDITOS", new Vector2(0.5f, 1f), new Vector2(0f, 0f));
        TMP_Text textoCreditos = CriarTexto(caixaCreditos.transform, "Texto",
            "PERSONAGEM: ANIMATED PIXEL ADVENTURER - RVROS\n\n" +
            "CENÁRIOS E INIMIGOS: SUNNYLAND, SUNNYLAND WINTER,\nSUPER GROTTO ESCAPE, GOTHICVANIA CHURCH - ANSIMUZ\n\n" +
            "A BRUXA E O SAPO: 2D PIXEL ART WITCH SPRITES - ELTHEN\n\n" +
            "ARMADILHAS E ITENS: PIXEL ADVENTURE - PIXEL FROG\n\n" +
            "CORAÇÕES: HEARTS AND HEALTH BAR - VAMPIREGIRL\n\n" +
            "GATA: BLACK CAT SPRITES - CARYSAURUS\n\n" +
            "MÚSICA: PASCAL BELISLE E ANSIMUZ\n\n" +
            "INTERFACE, ÍCONES E FONTES: KENNEY\n\n" +
            "MODO ONLINE: PHOTON PUN 2 - EXIT GAMES",
            new Vector2(0.5f, 0.5f), new Vector2(0f, 10f), TextAlignmentOptions.Center, 24f);
        textoCreditos.rectTransform.sizeDelta = new Vector2(1000f, 540f);
        textoCreditos.enableAutoSizing = true;   // nunca passa da caixa, mesmo que a lista cresca
        textoCreditos.fontSizeMin = 16f;
        textoCreditos.fontSizeMax = 24f;
        Button voltar2 = CriarBotao(caixaCreditos.transform, "BotaoVoltar", "VOLTAR", new Vector2(0f, -345f));
        RedimensionarBotao(voltar2, new Vector2(300f, 74f), 30f);

        // ===== Ligacoes
        UnityEventTools.AddPersistentListener(jogar.onClick, controlador.MostrarModos);
        UnityEventTools.AddPersistentListener(fases.onClick, controlador.MostrarFases);
        UnityEventTools.AddPersistentListener(controles.onClick, controlador.MostrarControles);
        UnityEventTools.AddPersistentListener(creditos.onClick, controlador.MostrarCreditos);
        UnityEventTools.AddPersistentListener(sair.onClick, controlador.Sair);
        UnityEventTools.AddPersistentListener(cartaoSozinho.onClick, controlador.JogarSozinho);
        UnityEventTools.AddPersistentListener(cartaoDois.onClick, controlador.JogarEmDois);
        UnityEventTools.AddPersistentListener(cartaoOnline.onClick, controlador.MostrarOnline);
        UnityEventTools.AddPersistentListener(voltarModo.onClick, controlador.MostrarPrincipal);
        UnityEventTools.AddPersistentListener(comecarOnline.onClick, controlador.ComecarOnline);
        UnityEventTools.AddPersistentListener(voltarOnline.onClick, controlador.SairDoOnline);
        UnityEventTools.AddPersistentListener(voltar1.onClick, controlador.MostrarPrincipal);
        UnityEventTools.AddPersistentListener(voltar2.onClick, controlador.MostrarPrincipal);
        UnityEventTools.AddPersistentListener(voltarFases.onClick, controlador.MostrarPrincipal);
        UnityEventTools.AddPersistentListener(coracoesFases.onClick, controlador.AlternarCoracoesNoMaximo);
        UnityEventTools.AddPersistentListener(jogadoresFases.onClick, controlador.AlternarJogadores);

        // Cada cartao chama IrParaFase("NomeDaCena").
        foreach ((Button botao, string cena) in botoesDeFase)
            UnityEventTools.AddStringPersistentListener(botao.onClick, controlador.IrParaFase, cena);

        SerializedObject so = new SerializedObject(controlador);
        so.FindProperty("painelPrincipal").objectReferenceValue = principal;
        so.FindProperty("painelModo").objectReferenceValue = painelModo;
        so.FindProperty("painelControles").objectReferenceValue = painelControles;
        so.FindProperty("painelCreditos").objectReferenceValue = painelCreditos;
        so.FindProperty("painelFases").objectReferenceValue = painelFases;
        so.FindProperty("painelOnline").objectReferenceValue = painelOnline;
        so.FindProperty("botaoCoracoes").objectReferenceValue = coracoesFases;
        so.FindProperty("botaoJogadores").objectReferenceValue = jogadoresFases;
        so.FindProperty("botaoSair").objectReferenceValue = sair;
        so.FindProperty("cartaoOnline").objectReferenceValue = cartaoOnline;
        so.ApplyModifiedProperties();

        foreach (GameObject p in new[] { painelModo, painelControles, painelCreditos, painelFases, painelOnline })
            p.SetActive(false);

        // ===== Navegacao do controle
        // Coluna em ciclo; o MUSICA entra antes do JOGAR ("cima" no JOGAR chega nele).
        LigarNavegacao(new[] { musica, jogar, fases, controles, creditos, sair }, vertical: true);
        LigarNavegacao(new[] { comecarOnline, voltarOnline }, vertical: false);

        // Cartoes de modo lado a lado; "baixo" vai ao VOLTAR, e dele "cima" volta.
        Button[] cartoesDeModo = { cartaoSozinho, cartaoDois, cartaoOnline };
        LigarNavegacao(cartoesDeModo, vertical: false);
        LigarLinhaAoBotao(cartoesDeModo, new[] { voltarModo });

        // Fases: cartoes lado a lado e, embaixo, a linha de opcoes.
        Button[] cartoesDeFase = botoesDeFase.ConvertAll(b => b.botao).ToArray();
        Button[] opcoesDeFase = { jogadoresFases, coracoesFases, voltarFases };
        LigarNavegacao(cartoesDeFase, vertical: false);
        LigarNavegacao(opcoesDeFase, vertical: false);
        LigarLinhaAoBotao(cartoesDeFase, opcoesDeFase);

        CriarEventSystem(jogar.gameObject);
    }

    /// <summary>
    /// Liga uma linha de cartoes a uma linha de botoes embaixo: "baixo" em
    /// qualquer cartao vai ao primeiro botao, "cima" em qualquer botao volta ao
    /// primeiro cartao. Sem isto o controle nao alcancava o VOLTAR.
    /// </summary>
    private static void LigarLinhaAoBotao(Button[] cartoes, Button[] botoes)
    {
        if (cartoes.Length == 0 || botoes.Length == 0)
            return;

        foreach (Button cartao in cartoes)
        {
            Navigation nav = cartao.navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnDown = botoes[0];
            cartao.navigation = nav;
        }

        foreach (Button botao in botoes)
        {
            Navigation nav = botao.navigation;
            nav.mode = Navigation.Mode.Explicit;
            nav.selectOnUp = cartoes[0];
            botao.navigation = nav;
        }
    }

    /// <summary>Vaga da tela online: placa escura com o heroi, o nome e uma linha de estado.</summary>
    private static void CriarVagaOnline(Transform pai, string nome, Vector2 posicao, Sprite heroi, Color corDoHeroi,
        string rotulo, out Image imagemDoHeroi, out TMP_Text estado)
    {
        Image placa = CriarPlaca(pai, nome, posicao, new Vector2(420f, 300f));

        imagemDoHeroi = CriarImagem(placa.transform, "Heroi", heroi, new Vector2(0.5f, 0.5f), new Vector2(0f, 40f), new Vector2(260f, 192f));
        imagemDoHeroi.color = corDoHeroi;

        FonteDeCabecalho(CriarTexto(placa.transform, "Nome", rotulo, new Vector2(0.5f, 0.5f), new Vector2(0f, -72f), TextAlignmentOptions.Center, 34f, CorTitulo))
            .rectTransform.sizeDelta = new Vector2(400f, 50f);

        estado = CriarTexto(placa.transform, "Estado", "", new Vector2(0.5f, 0.5f), new Vector2(0f, -116f), TextAlignmentOptions.Center, 22f, new Color(0.85f, 0.85f, 0.9f));
        estado.rectTransform.sizeDelta = new Vector2(400f, 36f);
    }

    /// <summary>Cartao "2 JOGADORES": o heroi vira dois, o segundo azulado como no jogo.</summary>
    private static void DuplicarHeroiNoCartao(Button cartao)
    {
        Transform icone = cartao.transform.Find("Icone");
        if (icone == null)
            return;

        RectTransform original = (RectTransform)icone;
        Vector2 centro = original.anchoredPosition;
        original.anchoredPosition = centro + new Vector2(-48f, 0f);

        GameObject copia = Object.Instantiate(icone.gameObject, cartao.transform);
        copia.name = "Icone2";
        RectTransform rect = (RectTransform)copia.transform;
        rect.anchoredPosition = centro + new Vector2(48f, 0f);
        copia.GetComponent<Image>().color = new Color(0.62f, 0.8f, 1f);
        // Logo depois do primeiro: o realce (moldura) continua por cima dos dois.
        copia.transform.SetSiblingIndex(icone.GetSiblingIndex() + 1);
    }

    private static void PintarIconeDoCartao(Button cartao, Color cor)
    {
        Transform icone = cartao.transform.Find("Icone");
        if (icone != null)
            icone.GetComponent<Image>().color = cor;
    }

    /// <summary>
    /// Liga os botoes em sequencia (Explicit) para o direcional do controle
    /// andar entre eles. O modo Automatic da Unity erra quando os botoes ficam
    /// dentro de paineis diferentes.
    /// </summary>
    private static void LigarNavegacao(Button[] botoes, bool vertical)
    {
        if (botoes == null || botoes.Length == 0)
            return;

        for (int i = 0; i < botoes.Length; i++)
        {
            if (botoes[i] == null)
                continue;

            Button anterior = botoes[(i - 1 + botoes.Length) % botoes.Length];
            Button proximo = botoes[(i + 1) % botoes.Length];

            Navigation nav = new Navigation { mode = Navigation.Mode.Explicit };

            if (vertical)
            {
                nav.selectOnUp = anterior;
                nav.selectOnDown = proximo;
            }
            else
            {
                nav.selectOnLeft = anterior;
                nav.selectOnRight = proximo;
            }

            botoes[i].navigation = nav;
        }
    }

    /// <summary>Cartao clicavel da selecao de fases: moldura, sprite do bioma e nome.</summary>
    private static Button CriarCartaoDeSelecao(Transform pai, NivelDef nivel, Vector2 posicao)
    {
        GameObject go = new GameObject("Cartao" + nivel.cena, typeof(RectTransform));
        go.transform.SetParent(pai, false);

        // Mesmo painel 9-slice das caixas; o hover tinge de amarelo.
        Image fundo = go.AddComponent<Image>();
        fundo.sprite = Carregar(UiArtGenerator.CaminhoPainel);
        fundo.type = Image.Type.Sliced;
        fundo.pixelsPerUnitMultiplier = 2f;

        Button botao = go.AddComponent<Button>();
        botao.targetGraphic = fundo;
        PintarBotao(botao);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicao;
        rect.sizeDelta = new Vector2(300f, 440f);

        Sprite icone = string.IsNullOrEmpty(nivel.icone) ? null : Carregar(nivel.icone);
        CriarImagem(go.transform, "Icone", icone, new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(240f, 240f));

        // Nome na fonte de titulo (com contorno); a linha de baixo quebra em duas
        // se precisar ("MESMO PC: UM NO TECLADO, OUTRO NO CONTROLE").
        TMP_Text titulo = FonteDeCabecalho(CriarTexto(go.transform, "Titulo", nivel.titulo, new Vector2(0.5f, 0f), new Vector2(0f, 100f), TextAlignmentOptions.Center, 30f, CorTitulo));
        titulo.rectTransform.sizeDelta = new Vector2(280f, 50f);
        titulo.enableAutoSizing = true;
        titulo.fontSizeMin = 20f;
        titulo.fontSizeMax = 30f;
        TMP_Text subtitulo = CriarTexto(go.transform, "Subtitulo", nivel.subtitulo, new Vector2(0.5f, 0f), new Vector2(0f, 46f), TextAlignmentOptions.Center, 18f, new Color(0.85f, 0.86f, 0.92f));
        subtitulo.rectTransform.sizeDelta = new Vector2(270f, 56f);

        // Sem seta: os cartoes ficam lado a lado e a seta de um encostaria no
        // vizinho. A moldura e o aumento de escala ja marcam o foco.
        AdicionarRealce(botao, comSeta: false);
        return botao;
    }

    // =====================================================================
    // Blocos reutilizaveis
    // =====================================================================

    private static Sprite Carregar(string caminho)
    {
        // Folha fatiada ("nome (32x32).png"): usa o primeiro quadro, e nao um
        // sub-sprite qualquer (icone da Fase 4 vem da folha da Bruxa).
        if (caminho.Contains("("))
        {
            Sprite primeiro = AnimationBuilder.SpriteFatiado(caminho, 0);
            if (primeiro != null)
                return primeiro;
        }

        Sprite s = AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
        if (s == null)
            Debug.LogWarning("[UI] Sprite nao encontrado: " + caminho);
        return s;
    }

    /// <summary>
    /// Painel que cobre a tela com uma camada escura. No menu as telas usam uma
    /// camada mais fechada (OpacidadeNoMenu): o titulo "CASTLE KNIGHT" e desenhado
    /// na arte de fundo e, com a camada padrao, aparecia atras dos titulos das telas.
    /// </summary>
    private static GameObject CriarPainelEscuro(Transform pai, string nome, float opacidade = 0.6f)
    {
        GameObject painel = CriarPainelTransparente(pai, nome);
        Image fundo = painel.AddComponent<Image>();
        fundo.color = new Color(0f, 0f, 0f, opacidade);
        return painel;
    }

    private static GameObject CriarPainelTransparente(Transform pai, string nome)
    {
        GameObject painel = new GameObject(nome, typeof(RectTransform));
        painel.transform.SetParent(pai, false);

        RectTransform rect = painel.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        // Todo painel navegavel ganha o guarda de foco. Num painel sem botoes ele
        // nao faz nada, entao sai mais barato poe-lo aqui do que em cada tela.
        painel.AddComponent<FocoDeMenu>();
        return painel;
    }

    /// <summary>Caixa centralizada: painel escuro 9-slice com borda creme e cantos chanfrados.</summary>
    private static GameObject CriarCaixa(Transform pai, string nome, Vector2 tamanho)
    {
        GameObject caixa = new GameObject(nome, typeof(RectTransform));
        caixa.transform.SetParent(pai, false);

        // Madeira com cantos de metal (Kenney). O sprite e 32x32 e so cresce pelo
        // 9-slice, entao o multiplicador baixo mantem a moldura grossa e legivel.
        Image fundo = caixa.AddComponent<Image>();
        fundo.sprite = Carregar(UiKit.Caixa);
        fundo.type = Image.Type.Sliced;
        fundo.pixelsPerUnitMultiplier = 1.9f;
        fundo.color = Color.white;

        RectTransform rect = caixa.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = Vector2.zero;
        rect.sizeDelta = tamanho;

        return caixa;
    }

    /// <summary>
    /// Icone do comando que troca sozinho entre a tecla e o botao do controle.
    /// Os dois sprites vem prontos do Input Prompts, entao aqui e so escolher
    /// qual mostrar; quem faz a troca em tempo real e o AvisoDeBotao.
    /// </summary>
    private static GameObject CriarTeclaAjustavel(Transform pai, Vector2 posicao)
    {
        GameObject go = new GameObject("IconePular", typeof(RectTransform));
        go.transform.SetParent(pai, false);

        Sprite teclado = Carregar(UiKit.TeclaEspaco);
        Sprite controle = Carregar(UiKit.BotaoA);

        Image imagem = go.AddComponent<Image>();
        imagem.sprite = teclado;
        imagem.raycastTarget = false;
        imagem.preserveAspect = true;

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicao;
        rect.sizeDelta = new Vector2(160f, 76f);

        AvisoDeBotao aviso = go.AddComponent<AvisoDeBotao>();
        SerializedObject so = new SerializedObject(aviso);
        so.FindProperty("icone").objectReferenceValue = imagem;
        so.FindProperty("spriteTeclado").objectReferenceValue = teclado;
        so.FindProperty("spriteControle").objectReferenceValue = controle;
        so.ApplyModifiedProperties();

        return go;
    }

    /// <summary>
    /// Icone pronto de tecla ou de botao do controle (Input Prompts). Todos sao
    /// 64x64, entao saem quadrados e alinhados sem nenhum ajuste por icone.
    /// </summary>
    private static Image CriarIcone(Transform pai, string nome, string caminho, Vector2 posicao, float lado = 72f)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);

        Image imagem = go.AddComponent<Image>();
        imagem.sprite = Carregar(caminho);
        imagem.raycastTarget = false;
        imagem.preserveAspect = true;

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicao;
        rect.sizeDelta = new Vector2(lado, lado);

        return imagem;
    }

    private static void CriarRotulo(Transform pai, string conteudo, Vector2 posicao, float tamanho = 26f)
    {
        TMP_Text texto = CriarTexto(pai, "Rotulo", conteudo, new Vector2(0.5f, 0.5f), posicao, TextAlignmentOptions.Left, tamanho);
        texto.rectTransform.pivot = new Vector2(0f, 0.5f);
        texto.rectTransform.sizeDelta = new Vector2(760f, 60f);
    }

    private static Image CriarImagem(Transform pai, string nome, Sprite sprite, Vector2 ancora, Vector2 posicao, Vector2 tamanho)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);

        Image imagem = go.AddComponent<Image>();
        imagem.sprite = sprite;
        imagem.preserveAspect = true;
        imagem.raycastTarget = false;

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = ancora;
        rect.anchoredPosition = posicao;
        rect.sizeDelta = tamanho;
        return imagem;
    }

    private static TMP_Text CriarTexto(Transform pai, string nome, string conteudo, Vector2 ancora, Vector2 posicao,
        TextAlignmentOptions alinhamento, float tamanhoFonte, Color? cor = null)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);

        TextMeshProUGUI texto = go.AddComponent<TextMeshProUGUI>();
        texto.text = conteudo;
        texto.fontSize = tamanhoFonte;
        texto.alignment = alinhamento;
        texto.color = cor ?? CorTexto;
        texto.raycastTarget = false;
        if (fonte != null)
            texto.font = fonte;

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = ancora;
        rect.anchoredPosition = posicao;
        rect.sizeDelta = new Vector2(700f, 90f);
        return texto;
    }

    private static Button CriarBotao(Transform pai, string nome, string rotulo, Vector2 posicao)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);

        // Botao creme do Kenney: contrasta com a madeira escura da caixa. As
        // cores do ColorBlock so tingem (branco = cor original do sprite).
        Image fundo = go.AddComponent<Image>();
        fundo.sprite = Carregar(UiKit.Botao);
        fundo.type = Image.Type.Sliced;
        fundo.pixelsPerUnitMultiplier = 2.6f;

        Button botao = go.AddComponent<Button>();
        botao.targetGraphic = fundo;
        PintarBotao(botao);

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicao;
        rect.sizeDelta = new Vector2(420f, 80f);

        // Texto escuro: o botao agora e creme, e o branco com sombra preta que
        // funcionava no botao verde ficaria ilegivel aqui. O realce claro por
        // baixo do texto faz o papel da antiga sombra.
        TMP_Text brilho = CriarTexto(go.transform, "Brilho", rotulo, new Vector2(0.5f, 0.5f), new Vector2(0f, -2f), TextAlignmentOptions.Center, 30f, new Color(1f, 1f, 1f, 0.55f));
        brilho.rectTransform.sizeDelta = rect.sizeDelta;
        TMP_Text texto = CriarTexto(go.transform, "Texto", rotulo, new Vector2(0.5f, 0.5f), new Vector2(0f, 1f), TextAlignmentOptions.Center, 30f, CorTextoEscuro);
        texto.rectTransform.sizeDelta = rect.sizeDelta;

        AdicionarRealce(botao);
        return botao;
    }

    /// <summary>
    /// Fundo do menu: a ilustracao cobrindo a tela inteira.
    ///
    /// A arte e panoramica (1376x768, ou 1,79) e a tela de referencia e 16:9
    /// (1,78), entao ela cobre praticamente sem sobra. O calculo de cobertura
    /// continua generico para o jogo nao quebrar numa tela 4:3: cresce pela
    /// dimensao que falta e deixa o excesso passar da borda, sem deformar.
    /// </summary>
    private static void CriarFundoDoMenu(Transform pai)
    {
        Sprite arte = Carregar(Art + "/UI/Menu/fundo_menu.jpg");
        if (arte == null)
        {
            Debug.LogWarning("[Setup] Arte do menu nao encontrada; o fundo fica liso.");
            return;
        }

        float proporcaoDaArte = arte.rect.width / arte.rect.height;
        float proporcaoDaTela = ResolucaoDeReferencia.x / ResolucaoDeReferencia.y;

        Vector2 tamanho = proporcaoDaArte > proporcaoDaTela
            ? new Vector2(ResolucaoDeReferencia.y * proporcaoDaArte, ResolucaoDeReferencia.y)
            : new Vector2(ResolucaoDeReferencia.x, ResolucaoDeReferencia.x / proporcaoDaArte);

        Image fundo = CriarImagem(pai, "ArteDoMenu", arte, new Vector2(0.5f, 0.5f), Vector2.zero, tamanho);
        fundo.raycastTarget = false;
    }

    /// <summary>
    /// Fundo das telas do menu: o pedaco de baixo da mesma ilustracao (floresta,
    /// rio, cavaleiro e gata), ampliado para cobrir a tela.
    ///
    /// Antes as telas so escureciam a arte inteira, e o logo "CASTLE KNIGHT" -
    /// que vem desenhado nela - continuava aparecendo atras dos titulos: o
    /// projeto mistura cores em espaco linear, entao nem 95% de preto apagava as
    /// letras claras. O logo ocupa o terco de cima da arte; o recorte pega os 60%
    /// de baixo, centralizado e na mesma proporcao, sem deformar.
    /// </summary>
    private static void CriarFundoSemLogo(Transform pai)
    {
        Sprite arte = Carregar(Art + "/UI/Menu/fundo_menu.jpg");
        if (arte == null)
            return;

        GameObject go = new GameObject("ArteSemLogo", typeof(RectTransform));
        go.transform.SetParent(pai, false);

        RawImage imagem = go.AddComponent<RawImage>();
        imagem.texture = arte.texture;
        const float recorte = 0.6f;
        imagem.uvRect = new Rect((1f - recorte) / 2f, 0f, recorte, recorte);
        imagem.raycastTarget = false;

        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    /// <summary>Tela do menu: recorte da arte sem o logo, uma camada escura e, por cima, o conteudo.</summary>
    private static GameObject CriarPainelDoMenu(Transform pai, string nome)
    {
        GameObject painel = CriarPainelTransparente(pai, nome);
        CriarFundoSemLogo(painel.transform);

        GameObject escurece = new GameObject("Escurece", typeof(RectTransform));
        escurece.transform.SetParent(painel.transform, false);
        Image camada = escurece.AddComponent<Image>();
        camada.color = new Color(0.02f, 0.02f, 0.05f, OpacidadeNoMenu);   // tambem segura os cliques
        RectTransform rect = escurece.GetComponent<RectTransform>();
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;

        return painel;
    }

    /// <summary>
    /// Poe o texto na fonte de titulo (Kenney Blocks), com contorno escuro e
    /// sombra: cabecalhos, nomes dos cartoes e os numeros do HUD. A fonte e grossa
    /// e de blocos como o logo da arte do menu, e o contorno garante leitura
    /// sobre qualquer fundo.
    /// </summary>
    private static TMP_Text FonteDeCabecalho(TMP_Text texto)
    {
        if (texto == null)
            return null;

        if (fonteTitulo != null)
            texto.font = fonteTitulo;
        if (materialTitulo != null)
            texto.fontSharedMaterial = materialTitulo;   // depois do font: trocar a fonte volta o material ao padrao

        return texto;
    }

    /// <summary>Texto corrido com contorno escuro, para o que fica direto sobre o cenario.</summary>
    private static TMP_Text ComContorno(TMP_Text texto)
    {
        if (texto != null && materialTextoContorno != null)
            texto.fontSharedMaterial = materialTextoContorno;

        return texto;
    }

    /// <summary>
    /// Titulo de tela numa faixa vermelha (Kenney): pontas dobradas e o meio
    /// esticado, em escala inteira (3x) para o pixel art nao borrar.
    ///
    /// Alem de bonita, a faixa resolve um defeito: as telas do menu ficam por
    /// cima da arte, que traz "CASTLE KNIGHT" desenhado, e o titulo de cada tela
    /// aparecia misturado com o logo. A faixa e opaca e tapa essa parte.
    /// </summary>
    private static TMP_Text CriarFaixa(Transform pai, string titulo, Vector2 ancora, Vector2 posicao, float tamanhoDoTexto = 46f)
    {
        const float lado = 32f * 3f;   // os pedacos tem 32 px

        // Largura pelo tamanho do titulo: as letras da Kenney Blocks tem por volta
        // de 0,9 do tamanho da fonte, mais as duas pontas e uma folga.
        float largura = titulo.Length * tamanhoDoTexto * 0.92f + lado * 2f + 40f;

        GameObject raiz = new GameObject("Faixa", typeof(RectTransform));
        raiz.transform.SetParent(pai, false);
        RectTransform rect = raiz.GetComponent<RectTransform>();
        rect.anchorMin = rect.anchorMax = ancora;
        rect.pivot = new Vector2(0.5f, 0.5f);
        rect.anchoredPosition = posicao;
        rect.sizeDelta = new Vector2(largura, lado);

        Image esquerda = CriarImagem(raiz.transform, "Esquerda", Carregar(UiKit.FaixaEsq), new Vector2(0f, 0.5f), Vector2.zero, new Vector2(lado, lado));
        Image direita = CriarImagem(raiz.transform, "Direita", Carregar(UiKit.FaixaDir), new Vector2(1f, 0.5f), Vector2.zero, new Vector2(lado, lado));

        Image meio = CriarImagem(raiz.transform, "Meio", Carregar(UiKit.FaixaMeio), new Vector2(0.5f, 0.5f), Vector2.zero, Vector2.zero);
        meio.preserveAspect = false;
        RectTransform rectMeio = meio.rectTransform;
        rectMeio.anchorMin = new Vector2(0f, 0.5f);
        rectMeio.anchorMax = new Vector2(1f, 0.5f);
        rectMeio.offsetMin = new Vector2(lado - 1f, -lado / 2f);   // 1 px por baixo das pontas: sem fresta
        rectMeio.offsetMax = new Vector2(-lado + 1f, lado / 2f);
        meio.transform.SetAsFirstSibling();
        esquerda.transform.SetAsLastSibling();
        direita.transform.SetAsLastSibling();

        // Texto creme com contorno vinho; sobe um pouco porque a dobra das
        // pontas fica embaixo e puxa o centro visual da faixa para cima.
        TMP_Text texto = CriarTexto(raiz.transform, "Titulo", titulo, new Vector2(0.5f, 0.5f), new Vector2(0f, 6f), TextAlignmentOptions.Center, tamanhoDoTexto, new Color(1f, 0.95f, 0.82f));
        texto.rectTransform.sizeDelta = new Vector2(largura - lado * 1.4f, lado);
        texto.enableAutoSizing = true;
        texto.fontSizeMax = tamanhoDoTexto;
        texto.fontSizeMin = tamanhoDoTexto * 0.6f;
        if (fonteTitulo != null)
            texto.font = fonteTitulo;
        if (materialFaixa != null)
            texto.fontSharedMaterial = materialFaixa;

        return texto;
    }

    /// <summary>Placa escura 9-slice (Kenney): fundo do HUD e das vagas do online.</summary>
    private static Image CriarPlaca(Transform pai, string nome, Vector2 posicao, Vector2 tamanho, Vector2? ancora = null)
    {
        Vector2 a = ancora ?? new Vector2(0.5f, 0.5f);
        Image placa = CriarImagem(pai, nome, Carregar(UiKit.Placa), a, posicao, tamanho);
        placa.preserveAspect = false;
        placa.type = Image.Type.Sliced;
        placa.pixelsPerUnitMultiplier = 1.4f;
        return placa;
    }

    /// <summary>Botao "MÚSICA: SIM / NÃO": o BotaoDeMusica liga/desliga e mantem o rotulo certo.</summary>
    private static Button CriarBotaoDeMusica(Transform pai, Vector2 posicao)
    {
        Button botao = CriarBotao(pai, "BotaoMusica", "MÚSICA: SIM", posicao);
        BotaoDeMusica comportamento = botao.gameObject.AddComponent<BotaoDeMusica>();
        UnityEventTools.AddPersistentListener(botao.onClick, comportamento.Alternar);
        return botao;
    }

    /// <summary>Muda o tamanho de um botao pronto e o de todos os textos dentro dele.</summary>
    private static void RedimensionarBotao(Button botao, Vector2 tamanho, float tamanhoDoTexto)
    {
        botao.GetComponent<RectTransform>().sizeDelta = tamanho;

        foreach (TMP_Text t in botao.GetComponentsInChildren<TMP_Text>(true))
        {
            t.rectTransform.sizeDelta = tamanho;
            t.fontSize = tamanhoDoTexto;
        }
    }

    /// <summary>
    /// Faz o rotulo do botao mostrar o atalho do dispositivo em uso, em vez de
    /// uma tecla fixa. Pega os dois TMP_Text do botao (o texto e o brilho atras).
    /// </summary>
    private static void LigarAtalho(Button botao, string rotulo,
        RotuloDeAtalho.Atalho tipo = RotuloDeAtalho.Atalho.Interagir, int indice = 0)
    {
        TMP_Text[] textos = botao.GetComponentsInChildren<TMP_Text>(true);

        RotuloDeAtalho componente = botao.gameObject.AddComponent<RotuloDeAtalho>();
        SerializedObject so = new SerializedObject(componente);

        SerializedProperty lista = so.FindProperty("textos");
        lista.arraySize = textos.Length;
        for (int i = 0; i < textos.Length; i++)
            lista.GetArrayElementAtIndex(i).objectReferenceValue = textos[i];

        so.FindProperty("rotulo").stringValue = rotulo;
        so.FindProperty("atalho").enumValueIndex = (int)tipo;
        so.FindProperty("indice").intValue = indice;
        so.ApplyModifiedProperties();
    }

    /// <summary>
    /// Cores do Button. O tint anterior clareava so uns 5%, o que some na pixel
    /// art: o foco agora escurece o botao de verdade, e quem faz o trabalho
    /// pesado e a moldura do RealceDeSelecao.
    /// </summary>
    private static void PintarBotao(Button botao)
    {
        ColorBlock cores = botao.colors;
        cores.normalColor = Color.white;
        cores.highlightedColor = new Color(1f, 0.88f, 0.45f);
        cores.selectedColor = new Color(1f, 0.88f, 0.45f);
        cores.pressedColor = new Color(0.7f, 0.62f, 0.32f);
        cores.disabledColor = new Color(0.45f, 0.45f, 0.5f, 0.6f);
        cores.fadeDuration = 0.06f;
        botao.colors = cores;
    }

    /// <summary>
    /// Poe a moldura dourada e a seta no botao e liga o RealceDeSelecao.
    ///
    /// A moldura fica esticada sobre o botao inteiro, com uma folga para fora,
    /// e o miolo dela e vazado: o botao continua aparecendo por dentro. Os dois
    /// nascem desligados; quem acende e apaga e o componente.
    /// </summary>
    private static void AdicionarRealce(Button botao, bool comSeta = true)
    {
        GameObject moldura = new GameObject("Moldura", typeof(RectTransform));
        moldura.transform.SetParent(botao.transform, false);
        Image molduraImagem = moldura.AddComponent<Image>();
        molduraImagem.sprite = Carregar(UiKit.Moldura);
        molduraImagem.type = Image.Type.Sliced;
        molduraImagem.pixelsPerUnitMultiplier = 3f;
        molduraImagem.raycastTarget = false;
        // Tingida de dourado: a moldura crua e marrom e sumia sobre o creme do
        // botao. O dourado conversa com o titulo e salta aos olhos.
        molduraImagem.color = new Color(1f, 0.78f, 0.2f);

        RectTransform molduraRect = moldura.GetComponent<RectTransform>();
        molduraRect.anchorMin = Vector2.zero;
        molduraRect.anchorMax = Vector2.one;
        molduraRect.offsetMin = new Vector2(-10f, -10f);
        molduraRect.offsetMax = new Vector2(10f, 10f);

        GameObject seta = null;

        if (comSeta)
        {
            seta = new GameObject("Seta", typeof(RectTransform));
            seta.transform.SetParent(botao.transform, false);
            Image setaImagem = seta.AddComponent<Image>();
            setaImagem.sprite = Carregar(UiArtGenerator.CaminhoSetaSelecao);
            setaImagem.raycastTarget = false;
            setaImagem.preserveAspect = true;

            RectTransform setaRect = seta.GetComponent<RectTransform>();
            setaRect.anchorMin = setaRect.anchorMax = new Vector2(0f, 0.5f);
            setaRect.pivot = new Vector2(1f, 0.5f);
            setaRect.anchoredPosition = new Vector2(-22f, 0f);
            setaRect.sizeDelta = new Vector2(30f, 42f);
            seta.SetActive(false);
        }

        moldura.SetActive(false);

        RealceDeSelecao realce = botao.gameObject.AddComponent<RealceDeSelecao>();
        SerializedObject so = new SerializedObject(realce);
        so.FindProperty("moldura").objectReferenceValue = moldura;
        so.FindProperty("seta").objectReferenceValue = seta;
        so.ApplyModifiedProperties();
    }
}
