using RentalTrack.Core;

// The nightly batch. Usage: RentalTrack.Nightly [server]
// Exit code 0 when every step worked, 1 at the first step that fails.
var server = args.Length > 0 ? args[0] : @".\SQLEXPRESS";
var job = new NightlyJob(new Db($"Data Source={server};Initial Catalog=RentalTrack;Integrated Security=True;Encrypt=False"));
return await job.Run(Console.Out) ? 0 : 1;
