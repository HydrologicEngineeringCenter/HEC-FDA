using HEC.FDA.Model.paireddata;
using Statistics;
using Statistics.Distributions;
using System;
using System.Linq;
using Xunit;

namespace HEC.FDA.ModelTest.unittests
{
    [Trait("RunsOn", "Remote")]
    public class UncertainPairedDataSamplingTests
    {
        // Zero ordinates make the existing strict correction's epsilon increments observable.
        [Theory]
        [InlineData(.025)]
        [InlineData(.5)]
        [InlineData(.975)]
        public void GraphicalSamplingUsesProbabilityDependentDirection(double probability)
        {
            UncertainPairedData curve = FlatCurve(UncertainPairedDataSamplingMode.SplitTopAndBottomMonotonicity);
            double[] expected = probability < .5
                ? new[] { 0, double.Epsilon, 2 * double.Epsilon }
                : new[] { -2 * double.Epsilon, -double.Epsilon, 0 };

            Assert.Equal(expected, curve.SamplePairedData(probability).Yvals.ToArray());
            Assert.Equal(new double[3], curve.SamplePairedDataRaw(probability).Yvals.ToArray());
            Assert.Equal(new double[3], curve.SamplePairedDataRawDeterministic().Yvals.ToArray());
            Assert.All(curve.Yvals, distribution => Assert.Equal(0, Assert.IsType<Deterministic>(distribution).Value));
        }

        [Fact]
        public void IterationSamplingUsesTheGeneratedProbabilityForCorrectionDirection()
        {
            UncertainPairedData curve = FlatCurve(UncertainPairedDataSamplingMode.SplitTopAndBottomMonotonicity);
            curve.GenerateRandomNumbers(1234, 32);
            Random expectedRandom = new(1234);
            bool sampledLower = false;
            bool sampledUpper = false;
            for (int i = 0; i < 32; i++)
            {
                double probability = expectedRandom.NextDouble();
                sampledLower |= probability < .5;
                sampledUpper |= probability >= .5;
                double[] expected = probability < .5
                    ? new[] { 0, double.Epsilon, 2 * double.Epsilon }
                    : new[] { -2 * double.Epsilon, -double.Epsilon, 0 };
                Assert.Equal(expected, curve.SamplePairedData(i, retrieveDeterministicRepresentation: false).Yvals.ToArray());
            }
            Assert.True(sampledLower && sampledUpper);
        }

        [Fact]
        public void DefaultConstructorArgumentRetainsWeakBottomUpSampling()
        {
            UncertainPairedData curve = new(new[] { .1, .5, .9 },
                new IDistribution[] { new Deterministic(3), new Deterministic(2), new Deterministic(1) },
                new CurveMetaData("Default curve"));

            Assert.Equal(UncertainPairedDataSamplingMode.BottomUpMonotonicity, curve.SamplingMode);
            foreach (double probability in new[] { .025, .5, .975 })
            {
                Assert.Equal(new[] { 3.0, 3.0, 3.0 }, curve.SamplePairedData(probability).Yvals.ToArray());
            }
            curve.GenerateRandomNumbers(1234, 1);
            Assert.Equal(new[] { 3.0, 3.0, 3.0 }, curve.SamplePairedData(0, false).Yvals.ToArray());
            Assert.Equal(new[] { 3.0, 3.0, 3.0 }, curve.SamplePairedData(-1, true).Yvals.ToArray());
        }

        [Theory]
        [InlineData(UncertainPairedDataSamplingMode.BottomUpMonotonicity, 3, 3)]
        [InlineData(UncertainPairedDataSamplingMode.SplitTopAndBottomMonotonicity, 1, 1)]
        public void DeterministicSamplingUsesTriangularModesAndSelectedCorrection(
            UncertainPairedDataSamplingMode samplingMode, double expectedFirst, double expectedLast)
        {
            UncertainPairedData curve = new(new[] { .1, .9 },
                new IDistribution[] { new Triangular(1, 3, 9), new Triangular(0, 1, 2) },
                new CurveMetaData("Triangular curve"), samplingMode);

            // A deterministic request needs no generated random numbers and ignores the iteration index.
            PairedData actual = curve.SamplePairedData(-1, retrieveDeterministicRepresentation: true);
            Assert.Equal(new[] { expectedFirst, expectedLast }, actual.Yvals.ToArray());
            Assert.Equal(new[] { 3.0, 1.0 }, curve.SamplePairedDataRawDeterministic().Yvals.ToArray());
        }

        private static UncertainPairedData FlatCurve(UncertainPairedDataSamplingMode samplingMode)
        {
            return new UncertainPairedData(new[] { .1, .5, .9 },
                new IDistribution[] { new Deterministic(0), new Deterministic(0), new Deterministic(0) },
                new CurveMetaData("Flat curve"), samplingMode);
        }
    }
}
