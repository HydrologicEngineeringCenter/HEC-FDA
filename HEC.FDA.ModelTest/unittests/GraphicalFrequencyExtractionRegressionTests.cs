using GraphicalUncertainPairedData = HEC.FDA.ModelTest.Helpers.LegacyGraphicalUncertainPairedData;
using HEC.FDA.Model.paireddata;
using HEC.FDA.Model.utilities;
using Statistics.Distributions;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using Xunit;

namespace HEC.FDA.ModelTest.unittests
{
    [Trait("RunsOn", "Remote")]
    public class GraphicalFrequencyExtractionRegressionTests
    {
        private const int EXCEEDANCE_PROBABILITY = 0;
        private const int MEAN_PARAMETER = 1;
        private const int STANDARD_DEVIATION_PARAMETER = 2;
        private const int LOWER_SAMPLE = 3;
        private const int MEDIAN_SAMPLE = 4;
        private const int UPPER_SAMPLE = 5;

        public static IEnumerable<object[]> Cases()
        {
            return ReadCases().Select(data => new object[] { data.Name });
        }

        // Answers were captured by running LessSimpleMethod in an isolated checkout of
        // ee17afb7bdbb8c032bd2d374f0aad56b0e6aed52, before tail extraction. The JSON records
        // every expanded probability and distribution parameter as round-trip doubles.
        // Comparisons use zero tolerance; the capture runtime is recorded in the JSON.
        [Theory]
        [MemberData(nameof(Cases))]
        public void LessSimpleMethodMatchesPreExtractionAnswers(string caseName)
        {
            RegressionCase data = ReadCases().Single(data => data.Name == caseName);
            var (probabilities, distributions) = GraphicalFrequencyCalculators.LessSimpleMethod(
                data.InputExceedanceProbabilities, data.InputValues, data.UsingStagesNotFlows,
                data.EquivalentRecordLength);

            Assert.Equal(data.ExpectedOrdinates.Length, probabilities.Length);
            Assert.Equal(data.ExpectedOrdinates.Length, distributions.Length);
            for (int i = 0; i < probabilities.Length; i++)
            {
                double mean;
                double standardDeviation;
                if (data.UsingStagesNotFlows)
                {
                    Normal distribution = Assert.IsType<Normal>(distributions[i]);
                    mean = distribution.Mean;
                    standardDeviation = distribution.StandardDeviation;
                }
                else
                {
                    LogNormal distribution = Assert.IsType<LogNormal>(distributions[i]);
                    mean = distribution.Mean;
                    standardDeviation = distribution.StandardDeviation;
                }

                double[] expected = data.ExpectedOrdinates[i];
                AssertExact(expected[EXCEEDANCE_PROBABILITY], probabilities[i], caseName, i, "exceedance probability");
                AssertExact(expected[MEAN_PARAMETER], mean, caseName, i, "mean parameter");
                AssertExact(expected[STANDARD_DEVIATION_PARAMETER], standardDeviation, caseName, i, "standard deviation parameter");
            }
        }

        // The same pre-extraction checkout sampled GraphicalUncertainPairedData at
        // 0.025, 0.5, and 0.975, including its monotonicity correction. All resulting
        // ordinates were saved in the JSON and are compared with zero tolerance.
        [Theory]
        [MemberData(nameof(Cases))]
        public void SampledCurvesMatchPreExtractionAnswers(string caseName)
        {
            RegressionCase data = ReadCases().Single(data => data.Name == caseName);
            GraphicalUncertainPairedData graphical = CreateGraphical(data);

            AssertCurve(data, graphical.SamplePairedData(.025), LOWER_SAMPLE, "0.025 sample");
            AssertCurve(data, graphical.SamplePairedData(.5), MEDIAN_SAMPLE, "0.5 sample");
            AssertCurve(data, graphical.SamplePairedData(.975), UPPER_SAMPLE, "0.975 sample");
        }

        // Deterministic graphical sampling uses the median curve. Expected values are
        // the 0.5 samples captured from the pre-extraction checkout, with zero tolerance.
        [Theory]
        [MemberData(nameof(Cases))]
        public void DeterministicCurveMatchesPreExtractionAnswers(string caseName)
        {
            RegressionCase data = ReadCases().Single(data => data.Name == caseName);
            GraphicalUncertainPairedData graphical = CreateGraphical(data);

            AssertCurve(data, graphical.SamplePairedData(-1, computeIsDeterministic: true),
                MEDIAN_SAMPLE, "deterministic sample");
        }

        private static GraphicalUncertainPairedData CreateGraphical(RegressionCase data)
        {
            return new GraphicalUncertainPairedData(data.InputExceedanceProbabilities, data.InputValues,
                data.EquivalentRecordLength, new CurveMetaData(data.Name), data.UsingStagesNotFlows);
        }

        private static void AssertCurve(RegressionCase data, PairedData actual, int column, string quantity)
        {
            Assert.Equal(data.ExpectedOrdinates.Length, actual.Xvals.Count);
            Assert.Equal(data.ExpectedOrdinates.Length, actual.Yvals.Count);
            for (int i = 0; i < data.ExpectedOrdinates.Length; i++)
            {
                double[] expected = data.ExpectedOrdinates[i];
                AssertExact(1 - expected[EXCEEDANCE_PROBABILITY], actual.Xvals[i], data.Name, i, "non-exceedance probability");
                AssertExact(expected[column], actual.Yvals[i], data.Name, i, quantity);
            }
        }

        private static void AssertExact(double expected, double actual, string caseName, int ordinate, string quantity)
        {
            Assert.True(expected.Equals(actual),
                $"{caseName}, ordinate {ordinate}, {quantity}: expected {expected:R}, actual {actual:R}, difference {actual - expected:R}.");
        }

        private static RegressionCase[] ReadCases()
        {
            using Stream stream = typeof(GraphicalFrequencyExtractionRegressionTests).Assembly
                .GetManifestResourceStream("GraphicalFrequencyRegressionData.json");
            Assert.NotNull(stream);
            using JsonDocument document = JsonDocument.Parse(stream);
            return document.RootElement.GetProperty("Cases").Deserialize<RegressionCase[]>();
        }

        public sealed class RegressionCase
        {
            public string Name { get; set; }
            public bool UsingStagesNotFlows { get; set; }
            public int EquivalentRecordLength { get; set; }
            public double[] InputExceedanceProbabilities { get; set; }
            public double[] InputValues { get; set; }
            public double[][] ExpectedOrdinates { get; set; }
        }
    }
}
