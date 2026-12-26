using System;

// Ogni controllo è un assert: se la logica si rompe il processo esce con errore.
static class Program
{
    static int Main(string[] args)
    {
        if (args.Length > 0 && args[0] == "dialoghi") { DialoghiTests.Scrivi("DIALOGHI.md"); return 0; }
        try
        {
            // senza argomenti gira tutto; con i nomi (es. "Balance Natale") solo quelli, così i gruppi vanno in parallelo
            var tutti = new (string nome, Action prova)[]
            {
                ("Rules", RulesTests.Run),
                ("Data", DataTests.Run),
                ("Endings", EndingsTests.Run),
                ("Price", PriceTests.Run),
                ("Registro", RegistroTests.Run),
                ("Cassa", CassaTests.Run),
                ("Village", VillageTests.Run),
                ("Botteghe", BottegheTests.Run),
                ("Balance", BalanceTests.Run),
                ("Natale", NataleTests.Run),
                ("Giulia", GiuliaTests.Run),
                ("Giornata", GiornataTests.Run),
                ("Mezzi", MezziTests.Run),
                ("Dialoghi", DialoghiTests.Run),
            };
            foreach (var a in args) if (!Array.Exists(tutti, x => x.nome == a)) throw new Exception("test sconosciuto: " + a);
            foreach (var (nome, prova) in tutti)
            {
                if (args.Length > 0 && Array.IndexOf(args, nome) < 0) continue;
                var t = System.Diagnostics.Stopwatch.StartNew();
                prova();
                Console.WriteLine($"[{nome}] {t.ElapsedMilliseconds} ms");
            }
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
