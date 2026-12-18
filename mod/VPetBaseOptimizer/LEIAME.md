# VPet Base Engine Optimizer (`VPetBaseOptimizer`)

Pacote de otimização do motor base do VPet (`VPet-Simulator.Core.dll`, `VPet-Simulator.Windows.Interface.dll` e `VPet-Simulator.Windows.dll`).

## Como Instalar / Usar

> **Importante:** Como este pacote substitui as DLLs do motor base do jogo (que são carregadas pelo executável do VPet antes mesmo do sistema de mods iniciar), **você não precisa clicar em "Ativar" no gerenciador de mods**. Basta executar o instalador `.bat` uma vez!

1. No VPet, vá em **Configurações → Organização de Mods → VPetBaseOptimizer** e clique em **"Ir para a pasta"**.
2. Execute o arquivo **`Aplicar_Otimizacao_Base.bat`**.
   - Ele fechará o VPet automaticamente, criará um backup das suas DLLs originais em `backup_original_vpet\` na raiz do VPet, copiará as DLLs otimizadas e reiniciará o jogo.
3. Para reverter para as DLLs originais da Steam a qualquer momento, basta executar **`Restaurar_Original.bat`**.

## Otimizações Aplicadas

1. **`[CORE-1]` Fim dos micro-travamentos por `GC.Collect()` ([`Main.xaml.cs`](../../src/VPet-Simulator.Core/VPet_Simulator.Core/Main.xaml.cs))**:
   - Removidas as chamadas forçadas a `Task.Run((Action)GC.Collect)` que ocorriam em toda troca entre `PetGrid` e `PetGrid2` (`Display` e `FindDisplayBorder`), eliminando as pausas de Gen-2 GC na UI thread do WPF.
2. **`[CORE-2]` Cache persistente de `CroppedBitmap[]` e `SpriteSheetSource` ([`PNGAnimation.cs`](../../src/VPet-Simulator.Core/VPet_Simulator.Core/PNGAnimation.cs), [`APNGAnimation.cs`](../../src/VPet-Simulator.Core/VPet_Simulator.Core/APNGAnimation.cs), [`Picture.cs`](../../src/VPet-Simulator.Core/VPet_Simulator.Core/Picture.cs), [`Function.cs`](../../src/VPet-Simulator.Core/VPet_Simulator.Core/Function.cs))**:
   - Fim do descarte imediato de `SpriteSheetSource` ao término de animações sem loop (`A_Start`, `C_End`, toques). O cache agora permanece quente até o `CleanupIdleCache` do `GraphCore` expirar.
   - Cache de cada frame recortado (`CroppedBitmap[]` congelado com `Freeze()`) para evitar alocações por frame a 25–60 FPS.
   - Atualização de frames via `Dispatcher.BeginInvoke(DispatcherPriority.Render)` sem bloquear a thread de animação.
   - Cache de `Function.MemoryUsage()` usando `Environment.WorkingSet` (500ms TTL) para acelerar a inicialização.
3. **`[CORE-3]` Abertura imediata do balão de fala junto com `A_Start` ([`Main.xaml.cs`](../../src/VPet-Simulator.Core/VPet_Simulator.Core/Main.xaml.cs))**:
   - `Main.Say` agora abre o `MsgBar.Show(...)` imediatamente em paralelo com o início da animação `A_Start`, cortando de **0.5s a 1.5s** de espera antes de o texto começar a aparecer.
4. **`[CORE-4]` Otimização de Timers e Tempo de Leitura Nativo no `MessageBar` ([`MessageBar.xaml.cs`](../../src/VPet-Simulator.Core/VPet_Simulator.Core/MessageBar.xaml.cs))**:
   - Redução de chamadas `Dispatcher.Invoke` bloqueantes no fade-out (`CloseTimer_Elapsed`) e no streaming (`DealWithUpdate`).
   - Cálculo nativo de tempo de leitura proporcional ao tamanho do texto em `DealWithStreamFinish` preservando valores maiores (`Math.Max`).
5. **`[CORE-5]` Resposta instantânea ao clique/carinho ([`Main.xaml.cs`](../../src/VPet-Simulator.Core/VPet_Simulator.Core/Main.xaml.cs))**:
   - `MainGrid_MouseLeftButtonDown` agora usa `ManualResetEventSlim` sinalizado no `MouseLeftButtonUp`, disparando cliques e carinhos imediatamente ao soltar o botão do mouse sem esperar o resto de `PressLength`.
6. **`[CORE-6]` Cache de monitores e acesso direto na UI thread ([`MWController.cs`](../../src/VPet-Simulator.Windows/VPet_Simulator.Windows/MWController.cs))**:
   - Evita chamadas `Dispatcher.Invoke` redundantes quando já na UI thread e faz cache de `Screen.AllScreens`.
