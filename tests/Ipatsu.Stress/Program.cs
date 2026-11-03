using Ipatsu.Stress;

var options = SimulationOptions.Parse(args);
Console.WriteLine($"Стрес-тест: {options.Matches} партій, seed з {options.FirstSeed}, потоків {options.Threads}, перевірка інваріантів кожні {options.CheckEvery} кроків");

var step = Math.Max(1, options.Matches / 20);
var report = Simulator.Run(options, done =>
{
    if (done % step == 0 || done == options.Matches)
    {
        Console.WriteLine($"  {done}/{options.Matches} ({done * 100 / options.Matches}%)");
    }
});

Console.WriteLine();
Console.WriteLine(report.ToText());
return report.Failures.Count == 0 ? 0 : 1;
