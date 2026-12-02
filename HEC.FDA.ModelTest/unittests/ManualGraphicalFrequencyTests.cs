using HEC.FDA.Model.utilities;
using Statistics;
using Statistics.Distributions;
using System;
using System.Linq;
using Xunit;

namespace HEC.FDA.ModelTest.unittests
{
    [Trait("RunsOn", "Remote")]
    public class ManualGraphicalFrequencyTests
    {
        // Expected centers follow a straight line in normal probability space, using the
        // Normal.InverseCDF approximation used by graphical extrapolation for its z scores.
        [Theory]
        [InlineData("Normal", true)]
        [InlineData("LogNormal", true)]
        [InlineData("Triangular", true)]
        [InlineData("Uniform", true)]
        [InlineData("Deterministic", true)]
        [InlineData("Normal", false)]
        [InlineData("LogNormal", false)]
        [InlineData("Triangular", false)]
        [InlineData("Uniform", false)]
        [InlineData("Deterministic", false)]
        public void AddedEndpointsUseSelectedCentersAndNativeUncertainty(string family, bool usingStagesNotFlows)
        {
            double[] probabilities = { .5, .01 };
            ContinuousDistribution[] input = { Distribution(family, 10), Distribution(family, 20) };
            string[] originalParameters = input.Select(distribution => distribution.ToXML().ToString()).ToArray();

            var (actualProbabilities, actual) = GraphicalFrequencyCalculators.ManualUncertainty(
                probabilities, input, usingStagesNotFlows);

            Assert.Equal(new[] { .9999, .5, .01, .0001 }, actualProbabilities);
            Assert.Equal(4, actual.Length);
            Assert.Same(input[0], actual[1]);
            Assert.Same(input[1], actual[2]);
            Assert.Equal(new[] { .5, .01 }, probabilities);
            Assert.Equal(originalParameters, input.Select(distribution => distribution.ToXML().ToString()).ToArray());
            Assert.Equal(input[0].GetType(), actual[0].GetType());
            Assert.Equal(input[1].GetType(), actual[3].GetType());
            Assert.Equal(input[0].SampleSize, actual[0].SampleSize);
            Assert.Equal(input[1].SampleSize, actual[3].SampleSize);

            double lowCenter = usingStagesNotFlows ? 9.99 : Math.Exp(.999 * Math.Log(10));
            foreach (double probability in new[] { .01, .5, .99 })
            {
                Assert.Equal(lowCenter, actual[0].InverseCDF(probability), 10);
            }

            Normal standardNormal = new();
            double zRatio = standardNormal.InverseCDF(.0001) / standardNormal.InverseCDF(.01);
            double highCenter = usingStagesNotFlows
                ? 10 + 10 * zRatio
                : Math.Exp(Math.Log(10) + (Math.Log(20) - Math.Log(10)) * zRatio);
            switch (family)
            {
                case "Normal":
                    Assert.Equal(0, Assert.IsType<Normal>(actual[0]).StandardDeviation);
                    Normal normal = Assert.IsType<Normal>(actual[3]);
                    Assert.Equal(highCenter, normal.Mean, 6);
                    Assert.Equal(2, normal.StandardDeviation);
                    break;
                case "LogNormal":
                    Assert.Equal(0, Assert.IsType<LogNormal>(actual[0]).StandardDeviation);
                    LogNormal logNormal = Assert.IsType<LogNormal>(actual[3]);
                    Assert.Equal(highCenter, logNormal.InverseCDF(.5), 6);
                    Assert.Equal(.25, logNormal.StandardDeviation);
                    break;
                case "Triangular":
                    Triangular low = Assert.IsType<Triangular>(actual[0]);
                    Assert.Equal(low.Min, low.MostLikely);
                    Assert.Equal(low.Max, low.MostLikely);
                    Triangular triangular = Assert.IsType<Triangular>(actual[3]);
                    Assert.Equal(highCenter, triangular.MostLikely, 6);
                    Assert.Equal(2, triangular.MostLikely - triangular.Min, 10);
                    Assert.Equal(6, triangular.Max - triangular.MostLikely, 10);
                    break;
                case "Uniform":
                    Uniform lowUniform = Assert.IsType<Uniform>(actual[0]);
                    Assert.Equal(lowUniform.Min, lowUniform.Max);
                    Uniform uniform = Assert.IsType<Uniform>(actual[3]);
                    Assert.Equal(highCenter, (uniform.Min + uniform.Max) / 2, 6);
                    Assert.Equal(6, uniform.Max - uniform.Min, 10);
                    break;
                case "Deterministic":
                    Assert.Equal(highCenter, Assert.IsType<Deterministic>(actual[3]).Value, 6);
                    break;
            }
        }

        [Theory]
        [InlineData(.5, .01, 4, 1)]
        [InlineData(.9999, .01, 3, 0)]
        [InlineData(.5, .0001, 3, 1)]
        [InlineData(.9999, .0001, 2, 0)]
        [InlineData(.99985, .00015, 2, 0)]
        public void AddsOnlyMissingEndpoints(double firstProbability, double lastProbability, int expectedCount, int offset)
        {
            ContinuousDistribution[] input = { new Normal(10, 1), new Normal(20, 3) };
            var (probabilities, distributions) = GraphicalFrequencyCalculators.ManualUncertainty(
                new[] { firstProbability, lastProbability }, input, true);

            Assert.Equal(expectedCount, probabilities.Length);
            Assert.Equal(expectedCount, distributions.Length);
            Assert.Equal(firstProbability, probabilities[offset]);
            Assert.Equal(lastProbability, probabilities[offset + 1]);
            Assert.Same(input[0], distributions[offset]);
            Assert.Same(input[1], distributions[offset + 1]);
        }

        [Theory]
        [InlineData(-10, -10.01)]
        [InlineData(0, -.0001)]
        public void FrequentStageEndpointUsesExistingExtrapolation(double center, double expected)
        {
            var (_, distributions) = GraphicalFrequencyCalculators.ManualUncertainty(
                new[] { .5, .01 }, new ContinuousDistribution[] { new Normal(center, 1), new Normal(20, 2) }, true);

            Normal endpoint = Assert.IsType<Normal>(distributions[0]);
            Assert.Equal(expected, endpoint.Mean, 10);
            Assert.Equal(0, endpoint.StandardDeviation);
        }

        [Fact]
        public void ZeroFlowUsesExistingLogFloorWithoutChangingSuppliedDistribution()
        {
            Normal zeroFlow = new Normal(0, 1);
            var (_, distributions) = GraphicalFrequencyCalculators.ManualUncertainty(
                new[] { .5, .01 }, new ContinuousDistribution[] { zeroFlow, new Normal(20, 2) }, false);

            Assert.Same(zeroFlow, distributions[1]);
            Assert.Equal(0, zeroFlow.Mean);
            Assert.Equal(Math.Exp(1.001 * Math.Log(.01)), distributions[0].InverseCDF(.5), 10);
        }

        [Fact]
        public void RejectsMixedDistributionFamilies()
        {
            Assert.Throws<ArgumentException>(() => GraphicalFrequencyCalculators.ManualUncertainty(
                new[] { .5, .01 }, new ContinuousDistribution[] { new Normal(10, 1), new Uniform(19, 21) }, true));
        }

        private static ContinuousDistribution Distribution(string family, double center)
        {
            ContinuousDistribution distribution = family switch
            {
                "Normal" => new Normal(center, 2),
                "LogNormal" => new LogNormal(Math.Log(center), .25),
                "Triangular" => new Triangular(center - 2, center, center + 6),
                "Uniform" => new Uniform(center - 3, center + 3),
                "Deterministic" => new Deterministic(center),
                _ => throw new ArgumentException(nameof(family))
            };
            distribution.SampleSize = 25;
            return distribution;
        }
    }
}
