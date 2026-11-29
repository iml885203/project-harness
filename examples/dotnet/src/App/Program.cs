using App;

#pragma warning disable RS0030 // the one process boundary: the standard streams are handed to Cli.Run here and nowhere else
return Cli.Run(args, Console.Out, Console.Error);
#pragma warning restore RS0030
