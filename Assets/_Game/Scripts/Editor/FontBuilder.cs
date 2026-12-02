using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

/// <summary>
/// Cria os TMP_FontAssets a partir dos .ttf, para a interface nao cair na fonte
/// lisa padrao do TextMesh Pro, e os materiais com contorno.
///
/// Sao duas fontes, as duas do Kenney (CC0) e as duas com o portugues inteiro
/// (til, cedilha, acentos):
/// - Kenney Blocks nos titulos e nos numeros do HUD: grossa, feita de blocos,
///   no mesmo espirito do logo "CASTLE KNIGHT" da arte do menu;
/// - Kenney Mini Square nos botoes e no texto corrido: mais encorpada e legivel
///   que a Kenney Pixel Square, que era fina demais e sumia sobre o cenario.
/// A Press Start 2P saiu dos titulos porque nao tem o til.
/// </summary>
public static class FontBuilder
{
    private const string Pasta = "Assets/_Game/Fonts";

    private const string TtfTitulo = Pasta + "/KenneyBlocks.ttf";
    private const string AssetTitulo = Pasta + "/KenneyBlocks SDF.asset";

    private const string TtfTexto = Pasta + "/KenneyMiniSquare.ttf";
    private const string AssetTexto = Pasta + "/KenneyMiniSquare SDF.asset";

    // As de antes ficam de reserva, caso uma das novas suma do projeto.
    private const string TtfReserva = Pasta + "/KenneyPixelSquare.ttf";
    private const string AssetReserva = Pasta + "/KenneyPixelSquare SDF.asset";

    /// <summary>Fonte do corpo do texto: botoes, tutorial, loja, creditos.</summary>
    public static TMP_FontAsset Garantir()
    {
        return Criar(TtfTexto, AssetTexto, "KenneyMiniSquare SDF")
            ?? Criar(TtfReserva, AssetReserva, "KenneyPixelSquare SDF");
    }

    /// <summary>Fonte dos cabecalhos de tela, das faixas e dos numeros do HUD.</summary>
    public static TMP_FontAsset GarantirTitulo()
    {
        return Criar(TtfTitulo, AssetTitulo, "KenneyBlocks SDF") ?? Garantir();
    }

    /// <summary>
    /// Material da fonte com contorno (e, se pedir, sombra) salvo como asset ao
    /// lado dela. Texto em cima do cenario precisa disso: creme puro sobre o ceu
    /// claro da floresta simplesmente sumia (era o caso do contador de
    /// diamantes). Sem outro material, o TextMesh Pro criaria uma copia por
    /// texto dentro da cena.
    /// </summary>
    public static Material MaterialComContorno(TMP_FontAsset fonte, string sufixo, Color contorno, float espessura, bool sombra)
    {
        if (fonte == null || fonte.material == null)
            return null;

        string caminho = Pasta + "/" + fonte.name + " " + sufixo + ".mat";
        Material material = AssetDatabase.LoadAssetAtPath<Material>(caminho);
        bool novo = material == null;

        if (novo)
            material = new Material(fonte.material);
        else
        {
            material.shader = fonte.material.shader;
            material.CopyPropertiesFromMaterial(fonte.material);
        }

        material.name = fonte.name + " " + sufixo;

        // O contorno do SDF fica centrado na borda da letra: metade para dentro,
        // metade para fora. O dilate engorda a face para ela nao afinar.
        material.EnableKeyword("OUTLINE_ON");
        material.SetFloat("_OutlineWidth", espessura);
        material.SetColor("_OutlineColor", contorno);
        material.SetFloat("_FaceDilate", espessura * 0.6f);

        if (sombra)
        {
            material.EnableKeyword("UNDERLAY_ON");
            material.SetColor("_UnderlayColor", new Color(0f, 0f, 0f, 0.55f));
            material.SetFloat("_UnderlayOffsetX", 0.7f);
            material.SetFloat("_UnderlayOffsetY", -0.7f);
            material.SetFloat("_UnderlayDilate", espessura);
            material.SetFloat("_UnderlaySoftness", 0f);
        }
        else
        {
            material.DisableKeyword("UNDERLAY_ON");
        }

        if (novo)
            AssetDatabase.CreateAsset(material, caminho);
        else
            EditorUtility.SetDirty(material);

        return material;
    }

    private static TMP_FontAsset Criar(string caminhoTtf, string caminhoAsset, string nome)
    {
        TMP_FontAsset existente = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(caminhoAsset);
        if (existente != null)
            return existente;

        Font ttf = AssetDatabase.LoadAssetAtPath<Font>(caminhoTtf);
        if (ttf == null)
        {
            Debug.LogWarning("[Setup] Fonte " + caminhoTtf + " nao encontrada.");
            return null;
        }

        // Atlas dinamico: os glifos sao gerados conforme aparecem no texto, entao
        // nao precisa listar os caracteres de antemao. Margem 9 para caber o
        // contorno grosso dos materiais acima sem cortar nas bordas do glifo.
        TMP_FontAsset fonte = TMP_FontAsset.CreateFontAsset(
            ttf, 40, 9, GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, true);

        if (fonte == null)
        {
            Debug.LogWarning("[Setup] Nao consegui gerar o TMP_FontAsset de " + nome + ".");
            return null;
        }

        fonte.name = nome;
        AssetDatabase.CreateAsset(fonte, caminhoAsset);

        // Material e atlas precisam virar sub-assets, senao somem ao recarregar.
        fonte.material.name = fonte.name + " Material";
        AssetDatabase.AddObjectToAsset(fonte.material, fonte);

        if (fonte.atlasTextures != null && fonte.atlasTextures.Length > 0 && fonte.atlasTextures[0] != null)
        {
            fonte.atlasTextures[0].name = fonte.name + " Atlas";
            AssetDatabase.AddObjectToAsset(fonte.atlasTextures[0], fonte);
        }

        AssetDatabase.SaveAssets();
        Debug.Log("[Setup] Fonte criada em " + caminhoAsset);
        return fonte;
    }
}
