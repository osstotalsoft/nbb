// Copyright (c) TotalSoft.
// This source code is licensed under the MIT license.

using BenchmarkDotNet.Running;

namespace MessagingBenchmarks
{
    public static class Program
    {
        public static void Main(string[] args) =>
            BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}
