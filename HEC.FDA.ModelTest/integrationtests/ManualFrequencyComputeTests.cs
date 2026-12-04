using HEC.FDA.Model.compute;
using HEC.FDA.Model.metrics;
using HEC.FDA.Model.paireddata;
using Statistics;
using Statistics.Distributions;
using System.Collections.Generic;
using Xunit;

namespace HEC.FDA.ModelTest.integrationtests
{
    [Trait("RunsOn", "Remote")]
    public class ManualFrequencyComputeTests
    {
        // Damages are 100, 200, and 300 at non-exceedance probabilities .0001, .5, and .9999.
        // Trapezoids plus the lower triangular and upper rectangular padding give 199.995.
        [Theory]
        [InlineData(true, true)]
        [InlineData(false, true)]
        [InlineData(true, false)]
        [InlineData(false, false)]
        public void ManualFrequencyReachesPreviewAndScenarioCompute(bool usingStagesNotFlows, bool deterministic)
        {
            double scale = usingStagesNotFlows ? 1 : 10;
            GraphicalUncertainPairedData frequency = FrequencyUncertainPairedDataFactory.CreateFromManualUncertainty(
                new[] { .9999, .5, .0001 },
                new ContinuousDistribution[] { new Normal(10 * scale, 0), new Normal(20 * scale, 0), new Normal(30 * scale, 0) },
                new CurveMetaData("Frequency"), usingStagesNotFlows);
            UncertainPairedData stageDamage = new(new[] { 0.0, 40.0 },
                new IDistribution[] { new Deterministic(0), new Deterministic(400) },
                new CurveMetaData("Residential", "Structure"));
            UncertainPairedData flowStage = new(new[] { 0.0, 400.0 },
                new IDistribution[] { new Deterministic(0), new Deterministic(40) }, new CurveMetaData("Rating"));

            ImpactAreaScenarioSimulation CreateSimulation()
            {
                var builder = ImpactAreaScenarioSimulation.Builder(1)
                    .WithStageDamages(new List<UncertainPairedData> { stageDamage });
                if (usingStagesNotFlows)
                {
                    builder.WithFrequencyStage(frequency);
                }
                else
                {
                    builder.WithFlowFrequency(frequency).WithFlowStage(flowStage);
                }
                return builder.Build();
            }

            ImpactAreaScenarioResults preview = CreateSimulation().PreviewCompute();
            Assert.Equal(199.995, preview.MeanExpectedAnnualConsequences(1, "Residential", "Structure"), 8);

            ImpactAreaScenarioResults result = CreateSimulation().Compute(
                new ConvergenceCriteria(minIterations: 1, maxIterations: 1), computeIsDeterministic: deterministic);
            Assert.Equal(199.995, result.MeanExpectedAnnualConsequences(1, "Residential", "Structure"), 8);
        }
    }
}
