// Mantem o jogo rodando quando a aba do navegador fica escondida.
//
// O Unity WebGL roda o laco do jogo com requestAnimationFrame, que o navegador
// para de chamar quando a aba sai da frente. Parado, o jogo nao responde ao
// Photon, e o servidor derruba a conexao em ~10 s (ClientTimeout). Basta trocar
// de aba para mandar o link a alguem para a sala sumir.
//
// Com a aba escondida, o laco passa a usar setTimeout, que o navegador desacelera
// (cerca de 1 vez por segundo), mas nao para: suficiente para a conexao viver.
// Quando a aba volta, o laco volta ao requestAnimationFrame normal.
mergeInto(LibraryManager.library, {
  SegundoPlano_Ligar__deps: ['$Browser'],
  SegundoPlano_Ligar: function (ligar) {
    Module.segundoPlanoLigado = !!ligar;

    if (Module.segundoPlanoInstalado)
      return;
    Module.segundoPlanoInstalado = true;

    // Como o laco rodava antes de a aba sumir, para voltar igual depois.
    var original = null;

    function trocarLaco(modo, valor) {
      if (!Browser.mainLoop.func)
        return;
      Browser.mainLoop.pause();
      Browser.mainLoop.timingMode = modo;
      Browser.mainLoop.timingValue = valor;
      Browser.mainLoop.resume();
    }

    document.addEventListener('visibilitychange', function () {
      if (document.hidden) {
        if (!Module.segundoPlanoLigado || original)
          return;
        original = { modo: Browser.mainLoop.timingMode, valor: Browser.mainLoop.timingValue };
        trocarLaco(0, 50);   // 0 = setTimeout (a cada 50 ms; o navegador estica para ~1 s)
      } else if (original) {
        var antes = original;
        original = null;
        trocarLaco(antes.modo, antes.valor);
      }
    });
  }
});
