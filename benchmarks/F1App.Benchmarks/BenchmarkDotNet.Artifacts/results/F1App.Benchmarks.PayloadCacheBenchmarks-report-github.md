```

BenchmarkDotNet v0.16.0-preview.1, Windows 11 (10.0.26300.10075)
Intel Core i5-10500 CPU 3.10GHz, 1 CPU, 12 logical and 6 physical cores
Memory: 15,85 GB Total, 4,4 GB Available
.NET SDK 11.0.100
  [Host]   : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  ShortRun : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=ShortRun  IterationCount=3  LaunchCount=1  
WarmupCount=3  

```
| Method           | Mean       | Error       | StdDev    | Gen0   | Allocated |
|----------------- |-----------:|------------:|----------:|-------:|----------:|
| ReadMiss         |   173.8 μs |    46.88 μs |   2.57 μs | 0.4883 |   3.25 KB |
| WriteThenReadHit | 4,495.0 μs | 2,830.16 μs | 155.13 μs |      - |    5.5 KB |
