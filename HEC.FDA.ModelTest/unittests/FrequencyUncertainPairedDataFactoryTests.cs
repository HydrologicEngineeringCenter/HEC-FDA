using HEC.FDA.Model.paireddata;
using Statistics;
using Statistics.Distributions;
using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace HEC.FDA.ModelTest.unittests
{
    [Trait("RunsOn", "Remote")]
    public class FrequencyUncertainPairedDataFactoryTests
    {
        // Answers were captured from LessSimpleMethod at commit ee17afb7bdbb8c032bd2d374f0aad56b0e6aed52
        // in an isolated checkout. The JSON contains round-trip doubles and the capture runtime.
        // Factory probabilities and distribution parameters must match those answers with zero tolerance.
        [Theory]
        [MemberData(nameof(GraphicalFrequencyExtractionRegressionTests.Cases), MemberType = typeof(GraphicalFrequencyExtractionRegressionTests))]
        public void LessSimpleFactoryMatchesCapturedDistributionParameters(string caseName)
        {
            var data = ReadCase(caseName);
            CurveMetaData metadata = new("Non-exceedance probability", data.UsingStagesNotFlows ? "Stage" : "Flow", caseName);

            GraphicalUncertainPairedData graphicalCurve = FrequencyUncertainPairedDataFactory.CreateFromLessSimple(
                data.InputExceedanceProbabilities, data.InputValues, data.EquivalentRecordLength, metadata, data.UsingStagesNotFlows);
            Assert.Equal(data.UsingStagesNotFlows, graphicalCurve.UsingStagesNotFlows);
            UncertainPairedData curve = graphicalCurve;

            Assert.Same(metadata, curve.CurveMetaData);
            Assert.Equal(UncertainPairedDataSamplingMode.SplitTopAndBottomMonotonicity, curve.SamplingMode);
            Assert.Equal(data.ExpectedOrdinates.Length, curve.Xvals.Length);
            Assert.Equal(data.ExpectedOrdinates.Length, curve.Yvals.Length);
            for (int i = 0; i < curve.Xvals.Length; i++)
            {
                double[] expected = data.ExpectedOrdinates[i];
                Assert.True((1 - expected[0]).Equals(curve.Xvals[i]), $"{caseName}, ordinate {i}: probability changed.");
                if (i > 0)
                {
                    Assert.True(curve.Xvals[i] > curve.Xvals[i - 1]);
                }
                double mean;
                double standardDeviation;
                if (data.UsingStagesNotFlows)
                {
                    Normal distribution = Assert.IsType<Normal>(curve.Yvals[i]);
                    mean = distribution.Mean;
                    standardDeviation = distribution.StandardDeviation;
                }
                else
                {
                    LogNormal distribution = Assert.IsType<LogNormal>(curve.Yvals[i]);
                    mean = distribution.Mean;
                    standardDeviation = distribution.StandardDeviation;
                }
                Assert.True(expected[1].Equals(mean), $"{caseName}, ordinate {i}: mean parameter changed.");
                Assert.True(expected[2].Equals(standardDeviation), $"{caseName}, ordinate {i}: standard deviation changed.");
            }
        }

        // Sampled answers were captured from GraphicalUncertainPairedData at commit
        // ee17afb7bdbb8c032bd2d374f0aad56b0e6aed52, including its monotonicity corrections.
        // The factory's ordinary UncertainPairedData must reproduce every ordinate with zero tolerance.
        [Theory]
        [MemberData(nameof(GraphicalFrequencyExtractionRegressionTests.Cases), MemberType = typeof(GraphicalFrequencyExtractionRegressionTests))]
        public void LessSimpleFactorySamplingMatchesCapturedCurves(string caseName)
        {
            var data = ReadCase(caseName);
            UncertainPairedData curve = FrequencyUncertainPairedDataFactory.CreateFromLessSimple(
                data.InputExceedanceProbabilities, data.InputValues, data.EquivalentRecordLength,
                new CurveMetaData(caseName), data.UsingStagesNotFlows);

            AssertCapturedCurve(data, curve.SamplePairedData(.025), 3);
            AssertCapturedCurve(data, curve.SamplePairedData(.5), 4);
            AssertCapturedCurve(data, curve.SamplePairedData(.975), 5);
            AssertCapturedCurve(data, curve.SamplePairedData(-1, retrieveDeterministicRepresentation: true), 4);
        }

        // Expected curves were captured from GraphicalUncertainPairedData at commit
        // ee17afb7bdbb8c032bd2d374f0aad56b0e6aed52. XML round trips must preserve these answers exactly.
        [Theory]
        [MemberData(nameof(GraphicalFrequencyExtractionRegressionTests.Cases), MemberType = typeof(GraphicalFrequencyExtractionRegressionTests))]
        public void LessSimpleFactoryXmlRoundTripMatchesCapturedCurves(string caseName)
        {
            var data = ReadCase(caseName);
            UncertainPairedData original = FrequencyUncertainPairedDataFactory.CreateFromLessSimple(
                data.InputExceedanceProbabilities, data.InputValues, data.EquivalentRecordLength,
                new CurveMetaData(caseName), data.UsingStagesNotFlows);
            UncertainPairedData restored = UncertainPairedData.ReadFromXML(original.WriteToXML());

            Assert.Equal(UncertainPairedDataSamplingMode.SplitTopAndBottomMonotonicity, restored.SamplingMode);
            AssertCapturedCurve(data, restored.SamplePairedData(.025), 3);
            AssertCapturedCurve(data, restored.SamplePairedData(.5), 4);
            AssertCapturedCurve(data, restored.SamplePairedData(.975), 5);
            AssertCapturedCurve(data, restored.SamplePairedData(-1, retrieveDeterministicRepresentation: true), 4);
        }

        // Both producers use the same seed; compare their iteration-based curves exactly.
        [Theory]
        [MemberData(nameof(GraphicalFrequencyExtractionRegressionTests.Cases), MemberType = typeof(GraphicalFrequencyExtractionRegressionTests))]
        public void LessSimpleFactoryIterationSamplingMatchesGraphicalProducer(string caseName)
        {
            var data = ReadCase(caseName);
            CurveMetaData metadata = new(caseName);
            UncertainPairedData curve = FrequencyUncertainPairedDataFactory.CreateFromLessSimple(
                data.InputExceedanceProbabilities, data.InputValues, data.EquivalentRecordLength, metadata, data.UsingStagesNotFlows);
            HEC.FDA.ModelTest.Helpers.LegacyGraphicalUncertainPairedData graphical = new(data.InputExceedanceProbabilities, data.InputValues,
                data.EquivalentRecordLength, metadata, data.UsingStagesNotFlows);
            curve.GenerateRandomNumbers(1234, 32);
            graphical.GenerateRandomNumbers(1234, 32);

            for (int i = 0; i < 32; i++)
            {
                PairedData expected = graphical.SamplePairedData(i, computeIsDeterministic: false);
                PairedData actual = curve.SamplePairedData(i, retrieveDeterministicRepresentation: false);
                Assert.Equal(expected.Xvals.ToArray(), actual.Xvals.ToArray());
                Assert.Equal(expected.Yvals.ToArray(), actual.Yvals.ToArray());
            }
        }

        [Theory]
        [InlineData(true)]
        [InlineData(false)]
        public void ManualFactoryPreservesOrdinateAlignmentAndMetadata(bool usingStagesNotFlows)
        {
            double[] probabilities = { .5, .1, .01 };
            ContinuousDistribution[] distributions =
            {
                new Triangular(8, 10, 16),
                new Triangular(18, 20, 26),
                new Triangular(28, 30, 36)
            };
            CurveMetaData metadata = new("Non-exceedance probability", usingStagesNotFlows ? "Stage" : "Flow", "Manual curve");

            GraphicalUncertainPairedData graphicalCurve = FrequencyUncertainPairedDataFactory.CreateFromManualUncertainty(
                probabilities, distributions, metadata, usingStagesNotFlows);
            Assert.Equal(usingStagesNotFlows, graphicalCurve.UsingStagesNotFlows);
            UncertainPairedData curve = graphicalCurve;

            Assert.Same(metadata, curve.CurveMetaData);
            Assert.False(curve.IsNull);
            Assert.Equal(UncertainPairedDataSamplingMode.SplitTopAndBottomMonotonicity, curve.SamplingMode);
            Assert.Equal(new[] { 1 - .9999, .5, .9, .99, 1 - .0001 }, curve.Xvals);
            Assert.Equal(5, curve.Yvals.Length);
            Assert.Equal(new[] { .5, .1, .01 }, probabilities);
            for (int i = 0; i < distributions.Length; i++)
            {
                Assert.Same(distributions[i], curve.Yvals[i + 1]);
            }

            Triangular low = Assert.IsType<Triangular>(curve.Yvals[0]);
            double expectedLow = usingStagesNotFlows ? 9.99 : Math.Exp(.999 * Math.Log(10));
            Assert.Equal(expectedLow, low.MostLikely, 10);
            Assert.Equal(low.MostLikely, low.Min);
            Assert.Equal(low.MostLikely, low.Max);

            // With no correction, sampling uses the triangular quantile rather than its mode.
            PairedData median = curve.SamplePairedDataRaw(.5);
            Assert.Equal(10 + 6 - Math.Sqrt(24), median.Yvals[1], 10);
            Assert.Equal(20 + 6 - Math.Sqrt(24), median.Yvals[2], 10);
            Assert.Equal(30 + 6 - Math.Sqrt(24), median.Yvals[3], 10);

            // Deterministic triangular ordinates retain their supplied modes.
            PairedData deterministic = curve.SamplePairedData(-1, retrieveDeterministicRepresentation: true);
            Assert.Equal(10, deterministic.Yvals[1]);
            Assert.Equal(20, deterministic.Yvals[2]);
            Assert.Equal(30, deterministic.Yvals[3]);
        }

        private static GraphicalFrequencyExtractionRegressionTests.RegressionCase ReadCase(string caseName)
        {
            using Stream stream = typeof(FrequencyUncertainPairedDataFactoryTests).Assembly
                .GetManifestResourceStream("GraphicalFrequencyRegressionData.json");
            Assert.NotNull(stream);
            using JsonDocument document = JsonDocument.Parse(stream);
            return document.RootElement.GetProperty("Cases")
                .Deserialize<GraphicalFrequencyExtractionRegressionTests.RegressionCase[]>()
                .Single(data => data.Name == caseName);
        }

        private static void AssertCapturedCurve(GraphicalFrequencyExtractionRegressionTests.RegressionCase data,
            PairedData actual, int sampleColumn)
        {
            Assert.Equal(data.ExpectedOrdinates.Length, actual.Xvals.Count);
            Assert.Equal(data.ExpectedOrdinates.Length, actual.Yvals.Count);
            for (int i = 0; i < actual.Xvals.Count; i++)
            {
                double[] expected = data.ExpectedOrdinates[i];
                Assert.True((1 - expected[0]).Equals(actual.Xvals[i]), $"{data.Name}, ordinate {i}: probability changed.");
                Assert.True(expected[sampleColumn].Equals(actual.Yvals[i]),
                    $"{data.Name}, ordinate {i}, sample column {sampleColumn}: expected {expected[sampleColumn]:R}, actual {actual.Yvals[i]:R}.");
            }
        }
    }
}
