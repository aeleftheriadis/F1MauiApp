```

BenchmarkDotNet v0.16.0-preview.1, Windows 11 (10.0.26300.10075)
Intel Core i5-10500 CPU 3.10GHz, 1 CPU, 12 logical and 6 physical cores
Memory: 15,85 GB Total, 3,19 GB Available
.NET SDK 11.0.100
  [Host] : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3
  Dry    : .NET 11.0.0 (11.0.0, 11.0.26.53018), X64 RyuJIT x86-64-v3

Job=Dry  IterationCount=1  LaunchCount=1  
RunStrategy=ColdStart  UnrollFactor=1  

```
| Method        | Mean     | Error | Allocated |
|-------------- |---------:|------:|----------:|
| DigestFromLog | 5.532 ms |    NA |   32352 B |
| ScrubPath     | 5.652 ms |    NA |     584 B |
| BuildIssueUri | 3.785 ms |    NA |    5608 B |
