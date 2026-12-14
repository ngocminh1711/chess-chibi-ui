using System;
using System.Collections;
using System.Threading.Tasks;
using ChibiRealms.Domain;
using ChibiRealms.Infrastructure;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;

namespace ChibiRealms.Tests
{
public class CasualSmoke
{
    [UnityTest]
    public IEnumerator TC_FEAT_004_US2_TwoGuestsCommitAndFinish()
    {
        var endpoint = Environment.GetEnvironmentVariable("CHIBI_SMOKE_ORIGIN");
        if (string.IsNullOrEmpty(endpoint))
            Assert.Ignore("Set CHIBI_SMOKE_ORIGIN to an isolated local test server.");
        using var first = new CasualClient();
        using var second = new CasualClient();
        int seenA = -1, seenB = -1;
        string resultA = "", resultB = "";
        first.Snapshot += s =>
        {
            seenA = s.sequence;
            resultA = s.status;
        };
        second.Snapshot += s =>
        {
            seenB = s.sequence;
            resultB = s.status;
        };
        Task boot = first.Start(endpoint, "chess");
        yield return Wait(() => boot.IsCompleted);
        boot.GetAwaiter().GetResult();
        yield return Wait(() => first.HasTicket);
        boot = second.Start(endpoint.Replace("127.0.0.1", "localhost"), "chess");
        yield return Wait(() => boot.IsCompleted);
        boot.GetAwaiter().GetResult();
        yield return Wait(() => seenA == 0 && seenB == 0);
        first.Play(new Move { from = new Square(4, 1), to = new Square(4, 3) }, 0);
        yield return Wait(() => seenA == 1 && seenB == 1);
        second.Resign(1);
        yield return Wait(() => resultA == "finished" && resultB == "finished");
    }
    private IEnumerator Wait(Func<bool> condition)
    {
        float until = Time.realtimeSinceStartup + 25;
        while (!condition())
        {
            Assert.Less(Time.realtimeSinceStartup, until, "Timed out waiting for the casual flow");
            yield return null;
        }
    }
}
}
