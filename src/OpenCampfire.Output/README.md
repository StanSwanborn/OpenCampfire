# OpenCampfire.Output

The process-wide output surface shared by every OpenCampfire component: the
`AppOutput` facade, the `IAppOutput` abstraction, and the console/file/log
writers behind them.

It is a dependency-free class library referenced by both `OpenCampfire.Core`
(the engine) and `OpenCampfire.CLI` (the terminal client), so neither one has
to depend on the other just to write a log line. Lines are tagged with their
source assembly and fanned out to the console and the shared log file.