using System.Reflection;
using System.Security.Cryptography;

namespace GeopoliticalWarfare.Integration;

// Exact binary audit evidence, not proof of live Harmony patch correctness.
// Call before binding/patching; changed binaries require a new audit, never fuzzy matching.
internal static class TargetFingerprint
{
    internal const string RimPactsSha256="96435aec35c7bd84c435597a04aadf978bda985cec60b16cd0a2ac76878c8422";
    internal const string GameSha256="0be7a7ea4b3111d4430f45b36c234a5e43287880b0514b23915f2ef9a0629e16";
    private static readonly (string Name,int Rid,string Hash)[] Expected={
        ("PickTarget",9165,"e8e1718519a2043243edc4217636a9637c147938b4ec98826297ebf32dab5259"),
        ("TtWarTry",5531,"4a3671a307a9b2e4abbaf7cc99c4360be70abcf690e7b81df9cfd5066cb686df"),
        ("ProcessOffensivePlans",9156,"7d7f42bef166abe359bb4511a0749a6de6771378c1a1712f453ff5220ccffa23"),
        ("CanOrderPuppetAttack",9236,"d1ffda9bc0c8961244673022d2f7165adfffc1bae2eadd224875927e7c39890a"),
        ("MpQueueOffensive",2438,"f4972300867f1af64a2a036a1e7e85c70838763a9f3a88b383102b7cff5c3cd0"),
        ("MpPurgeQueue",2468,"3baf7f000555d490eeeefc1aa872ecf979fd2973f40c85c028171f6c990af1b1"),
        ("MlQueueCrusadeOffensive",4748,"cd4b9a0aae0c331a05b9334526b2830626a2b8d15a5964ff0787427b1e066401"),
        ("N6OffensiveNow",3428,"b5547bfa280dfe925a4fbc4a5f9887f584fa9cfc9ca18a0ab2bcac3a965e03dd"),
        ("YrFateTarget",6684,"7eb4e9c0d0968a9f2002df8103750e40bff44762279dc3fdbdf291779b33905a"),
        ("WorldWarTreeQuarterAutoRetake",9725,"0a481041d5588131065a45df7ed2b1cf5afa49b93e9f39991f2c45f4f87eb372"),
        ("WorldWarQuestPickAssault",9827,"a14a551920740d31f3e85e8170c2cc73fb9841491156f23862f01ff61cd2a401"),
        ("MhOrderAttack",2618,"b8ad53394766d222cfb4361836bdd533a99cf82619249e468b46de4b7f00133d"),
        ("HyLandRequest",4424,"060547b07aab2bb79db4ade80488cc094ab15e69fbcd199bc048b2bcd6ec86a2"),
        ("OsOrderAttack",5124,"fc886edc3de4c702b2e172bae8bf8c5ea97164f4dc31906215a42191db4ad39b"),
        ("MlSkyRequest",4778,"ecf881bd9426b68c34c1b80e9061997e3a22b42550cbab6912bc6cad599c777d"),
        ("WorldWarRaidPickSender",9856,"dc396a435d17294db14078de938610d07b836e9ac7e33c34f84ae27bbd90866c"),
        ("AtFrontAttack",975,"b5b6da1c9961d4bfd2ac90258e817b38cccde7e76650b7f5ab46ae3a8f975bcc"),
        ("AtTargetStrike",977,"3e82aefd5fa7b7f340a8f53132a14679a702528aaef70b1e4047e2da1c207eac"),
        ("AxRaidOpen",3214,"ca34bffd2a52a5fe06140fa1d4623698dbc97a3bc937deb39cdf15cec48ceb01"),
        ("AdRetakeTry",3601,"60c2fd148d241be52aee3bd643e2936f3ea593b557878756fd1bca1a219f0737"),
        ("NxDevSpectatePair",5415,"1c3b8f693feb954e03666ebf806fae3ebdb1883cdd7a72871a7e3fb3235adb0b"),
        ("TtWarnChosen",5514,"affd9556051104d850d0310fc5f4408ecdd4c9fb8a7c8c7f00e8754f3b90013b"),
        ("RkPmcRogueStrike",6089,"bbc0d0d75bd8939f40b2b5cf092615c3eb690b7e088219f51d7fdbd7e099bad1"),
        ("RkSdPurgeStart",6141,"3c6ddec046725499fd878384d9685e38fbcf44068c6273a35b0bb2007a147cd"),
        ("VnPunitiveRun",6331,"8f618ec4a8bf20faf1e9b0d2887b41f88451440d31106b40d017f41fbc627d62"),
        ("AnnounceOffensive",9182,"c6d31e5a5894449908bd4097dd8975373500e782bb7a13cc3057067fa3683907"),
        ("OrderPuppetAttack",9237,"61657e3ee57ad1bae91fd7752eb41e1bd7f884d3bad664f464482dbabcdaaab6"),
        ("ResolveConquestAfterDefendLoss",9255,"ec4355c0eaf082422d19de49bde657db1630239371026d1535d779b137ea3933"),
        ("MlSkyReqTarget",4777,"47494583edb648a6029459e313a80f305f99d72642286739d8d91d2ed4e63e9e"),
        ("LgcRiseAnnounce",2056,"0677ec9bc6be872689f4dd5b9781afdd65c40050451713318f475f135d79e22d"),
        ("RlKnPurgeRaidStart",2312,"d3d1248ceabd543e3a6cd05e67a66bb90a1faa0e6a65a2a42b3eb9907e85f2eb"),
        ("EpPendAnnounce",4162,"b7367bdbc4e6aa53e9f8c9740e56bb61bd9fa3c5798c63d075afa8571dbef7f3"),
        ("WfAnnounce",6517,"a25055ad3606d7b7171bff39446158bca3d92c14d5ab83bb7c0aaff94179c757"),
        ("Ft2StartTrack",8435,"cab07661ab47de51f6115a25528c2223ea366c915f2df8af584118225a8cdbf5"),
        ("TryRevertConquered",8963,"9d8af2a57311f3f7d982b3a71081e4b1230f4eb06b3920b50205eafab53a902d")
    };
    private static readonly (int Rid,string Hash)[] NestedExpected={
        (20260,"d4dc0a2959304d690a10db915490d2b8afdb998d85e8c4a5f7d36de0c2e81cfc")
    };
    private static string Hash(byte[] bytes)=>Convert.ToHexString(SHA256.HashData(bytes));
    private static void CheckFile(Assembly assembly,string expected)
    {
        if(string.IsNullOrEmpty(assembly.Location))throw new InvalidOperationException("Cannot verify assembly file: "+assembly.FullName);
        using var stream=File.OpenRead(assembly.Location);
        if(!Convert.ToHexString(SHA256.HashData(stream)).Equals(expected,StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException("Unaudited assembly: "+assembly.FullName);
    }
    internal static IReadOnlyDictionary<string,MethodInfo> Verify(Assembly rimPacts,Assembly game)
    {
        CheckFile(rimPacts,RimPactsSha256);
        CheckFile(game,GameSha256);
        var resolved=new Dictionary<string,MethodInfo>();
        foreach(var entry in Expected)
        {
            var method=rimPacts.ManifestModule.ResolveMethod(0x06000000|entry.Rid) as MethodInfo;
            if(method==null||method.Name!=entry.Name||method.DeclaringType?.FullName!="RimPacts.WorldComponent_RimPacts")
                throw new InvalidOperationException("Target token mismatch: "+entry.Name);
            var il=method.GetMethodBody()?.GetILAsByteArray();
            if(il==null||!Hash(il).Equals(entry.Hash,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Target IL changed: "+entry.Name);
            resolved.Add(entry.Name,method);
        }
        foreach(var entry in NestedExpected)
        {
            var method=rimPacts.ManifestModule.ResolveMethod(0x06000000|entry.Rid) as MethodInfo;
            if(method==null||method.Name!="<VnPunitiveRun>b__7"||
               method.DeclaringType?.FullName!="RimPacts.WorldComponent_RimPacts+<>c__DisplayClass13206_2")
                throw new InvalidOperationException("Nested target token mismatch: "+entry.Rid);
            var il=method.GetMethodBody()?.GetILAsByteArray();
            if(il==null||!Hash(il).Equals(entry.Hash,StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Nested target IL changed: "+method.Name);
            resolved.Add("VnPunitiveRun>b__7",method);
        }
        return resolved;
    }
}
