using System;

// Ogni controllo è un assert: se la logica si rompe il processo esce con errore.
static class Program
{
    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "dialoghi") { DialoghiTests.Scrivi("DIALOGHI.md"); return 0; }
        try
        {
            RulesTests.Run();
            DataTests.Run();
            EndingsTests.Run();
            PriceTests.Run();
            CassaTests.Run();
            VillageTests.Run();
            BottegheTests.Run();
            BalanceTests.Run();
            NataleTests.Run();
            GiuliaTests.Run();
            GiornataTests.Run();
            MezziTests.Run();
            DialoghiTests.Run();
            Console.WriteLine("=== Tutti i test passati ===");
            return 0;
        }
        catch (Exception e)
        {
            Console.WriteLine($"ERRORE: {e.Message}");
            return 1;
        }
    }
}
