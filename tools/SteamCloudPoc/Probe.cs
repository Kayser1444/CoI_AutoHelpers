using System;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using Mafi;
using Mafi.Core;
using Mafi.Core.Console;
using Mafi.Core.GameLoop;
using Steamworks;

namespace CoI.AutoHelpers.SteamCloudPoc;

// Each assembly registers its own command. Unity serializes both commands on the
// main thread. Always read the shared file again rather than caching a mod's copy.
[GlobalDependency(RegistrationMode.AsSelf, false, false)]
public sealed class CloudProbe
{
    private const string FileName = "ah-coi-preferences-poc-v1.json";
#if CLOUD_POC_BDT
    private const string Command = "ah_cloud_bdt";
    private const bool IsBdt = true;
#elif CLOUD_POC_AFD
    private const string Command = "ah_cloud_afd";
    private const bool IsBdt = false;
#else
#error Only use this test with DesignerToolkit or AutoForestryDesignations
#endif

    public CloudProbe(IGameLoopEvents events, GameConsoleCommandsExecutor console)
    {
        events.RegisterRendererInitState(this, () =>
        {
            console.ScanObjectForConsoleCommands(new Commands(), ignoreDuplicates: true);
            Log.Info("[AH.CloudPoC] registered " + Command + " from " + typeof(CloudProbe).Assembly.GetName().Name);
        });
    }

    private sealed class Commands
    {
        [ConsoleCommand(true, true, "Read the shared test file with show, or bump <expected revision> to write one test counter.", Command)]
        private GameCommandResult Run(string action = "show", int expected = -1)
        {
            try
            {
                if (!SteamClient.IsValid || (uint)SteamClient.AppId != 1594320 || !SteamClient.IsLoggedOn ||
                    !SteamRemoteStorage.IsCloudEnabledForAccount || !SteamRemoteStorage.IsCloudEnabledForApp)
                    throw new InvalidOperationException("CoI Steam Cloud is unavailable.");
                int before = SteamRemoteStorage.FileCount;
                bool exists = SteamRemoteStorage.FileExists(FileName);
                var (bdt, afd) = exists ? Decode(Read()) : (0, 0);
                if (action == "bump")
                {
                    if (expected != bdt + afd || (exists && expected == 0))
                        throw new InvalidOperationException($"Expected revision {expected}, found {bdt + afd}. No write.");
                    var bytes = Encode(bdt + (IsBdt ? 1 : 0), afd + (IsBdt ? 0 : 1));
                    if (SteamRemoteStorage.QuotaRemainingBytes < (ulong)bytes.Length)
                        throw new InvalidOperationException("Insufficient Cloud bytes.");
                    SteamWrite.Write(FileName, bytes);
                    var actual = Read();
                    if (!actual.SequenceEqual(bytes)) throw new InvalidOperationException("Readback mismatch.");
                    (bdt, afd) = Decode(actual);
                    exists = true;
                    if (SteamRemoteStorage.FileCount != before + (expected == 0 ? 1 : 0))
                        throw new InvalidOperationException($"Unexpected API count {before}->{SteamRemoteStorage.FileCount} after write.");
                }
                else if (action != "show")
                    throw new ArgumentException("Use show or bump <expected revision>.");

                string result = $"{Command} {action} file={FileName} exists={exists} rev={bdt + afd} BDT={bdt} AFD={afd} " +
                    $"apiFiles={before}->{SteamRemoteStorage.FileCount} bytes={(exists ? SteamRemoteStorage.FileSize(FileName) : 0)}";
                Log.Info("[AH.CloudPoC] " + result);
                return GameCommandResult.Success(result);
            }
            catch (Exception ex)
            {
                Log.Warning("[AH.CloudPoC] " + Command + " " + ex);
                return GameCommandResult.Error(ex.Message);
            }
        }
    }

    private static byte[] Read()
    {
        int size = SteamRemoteStorage.FileSize(FileName);
        if (size <= 0 || size > 200) throw new InvalidOperationException("Unexpected test file size.");
        var data = SteamRemoteStorage.FileRead(FileName);
        if (data == null || data.Length != size) throw new InvalidOperationException("Incomplete read.");
        return data;
    }

    private static byte[] Encode(int bdt, int afd) => Encoding.UTF8.GetBytes(
        FormattableString.Invariant($"{{\"poc\":1,\"DesignerToolkit\":{{\"counter\":{bdt}}},\"AutoForestryDesignations\":{{\"counter\":{afd}}}}}"));

    // Accept only this probe's canonical document. Never replace unexpected fields.
    private static (int bdt, int afd) Decode(byte[] data)
    {
        var numbers = Regex.Matches(Encoding.UTF8.GetString(data), "[0-9]+");
        if (numbers.Count != 3 || !int.TryParse(numbers[1].Value, out var bdt) ||
            !int.TryParse(numbers[2].Value, out var afd) || bdt > 1000000 || afd > 1000000 ||
            !Encode(bdt, afd).SequenceEqual(data))
            throw new InvalidOperationException("Unrecognized Cloud file. No write.");
        return (bdt, afd);
    }
}
