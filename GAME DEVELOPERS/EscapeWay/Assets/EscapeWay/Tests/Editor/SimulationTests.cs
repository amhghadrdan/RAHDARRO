using EscapeWay.Domain;
using NUnit.Framework;

namespace EscapeWay.Tests
{
    public sealed class SimulationTests
    {
        [TestCase(0)] [TestCase(1)] [TestCase(2)] [TestCase(3)]
        public void SeededMirroredMatchIsReproducible(int variant)
        {
            var a=MatchSimulation.Play(20261023,variant,MatchMode.Competitive);
            var b=MatchSimulation.Play(20261023,variant,MatchMode.Competitive);
            Assert.That(a.winner,Is.EqualTo(b.winner)); Assert.That(a.turns,Is.EqualTo(b.turns)); Assert.That(a.walls,Is.EqualTo(b.walls)); Assert.That(a.reason,Is.EqualTo(b.reason));
            Assert.That(a.invariantFailure,Is.False); Assert.That(a.turns,Is.GreaterThan(1));
        }
    }
}
