

using HEC.FDA.Model.compute;
using HEC.FDA.Model.metrics;
using HEC.FDA.Model.paireddata;
using Statistics;
using Statistics.Distributions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Diagnostics.Contracts;
using System.Threading;
using System.Xml.Linq;
using Xunit;

namespace HEC.FDA.ModelTest.unittests
{
    [Trait("RunsOn", "Remote")]
    public class SimulationShould
    {
        static double[] Flows = { 0, 100000 };
        static double[] Stages = { 0, 15, 30 };
        static string xLabel = "x label";
        static string yLabel = "y label";
        static string name = "name";
        static string damCat = "residential";
        static string assetCat = "Structure";
        CurveMetaData metaData = new CurveMetaData(xLabel, yLabel, name, damCat, assetCat);
        static int id = 1;
        private int seed = 3456;

        [Theory]
        [InlineData(150000)]
        public void ComputeEAD(double expected)
        {
            ConvergenceCriteria convergenceCriteria = new ConvergenceCriteria(minIterations: 1, maxIterations: 1);
            ContinuousDistribution flow_frequency = new Uniform(0, 100000, 1000);
            //create a stage distribution
            IDistribution[] stages = new IDistribution[2];
            for (int i = 0; i < 2; i++)
            {
                stages[i] = IDistributionFactory.FactoryUniform(0, 30 * i, 10);
            }
            UncertainPairedData flow_stage = new UncertainPairedData(Flows, stages, metaData);
            //create a damage distribution
            IDistribution[] damages = new IDistribution[3]
            {
                    new Uniform(0, 0, 10),
                    new Uniform(0, 600000, 10),
                    new Uniform(0, 600000, 10)
            };
            UncertainPairedData stage_damage = new UncertainPairedData(Stages, damages, metaData);
            List<UncertainPairedData> upd = new List<UncertainPairedData>();
            upd.Add(stage_damage);

            Threshold threshold = new Threshold(1, convergenceCriteria, ThresholdEnum.DefaultExteriorStage, 150000);//do we want to access this through _results?
            ImpactAreaScenarioSimulation simulation = ImpactAreaScenarioSimulation.Builder(id)
                .WithFlowFrequency(flow_frequency)
                .WithFlowStage(flow_stage)
                .WithStageDamages(upd)
                .WithAdditionalThreshold(threshold)
                .Build();
            ImpactAreaScenarioResults impactAreaScenarioResult = simulation.Compute(convergenceCriteria, computeIsDeterministic: true); //here we test compute, below we test preview compute 
            double actual = impactAreaScenarioResult.MeanExpectedAnnualConsequences(id, damCat, assetCat);
            double difference = expected - actual;
            double relativeDifference = Math.Abs(difference / expected);
            Assert.True(relativeDifference < .01);
        }

        [Theory]
        [InlineData(150000)]
        public void ComputeEALL(double expected)
        {
            CurveMetaData lifeLossMetaData = new CurveMetaData(xLabel, yLabel, name, "LifeLoss", "LifeLoss");
            ConvergenceCriteria convergenceCriteria = new ConvergenceCriteria(minIterations: 1, maxIterations: 1);
            ContinuousDistribution flow_frequency = new Uniform(0, 100000, 1000);
            //create a stage distribution
            IDistribution[] stages = new IDistribution[2];
            for (int i = 0; i < 2; i++)
            {
                stages[i] = IDistributionFactory.FactoryUniform(0, 30 * i, 10);
            }
            UncertainPairedData flow_stage = new UncertainPairedData(Flows, stages, lifeLossMetaData);
            //create a damage distribution
            IDistribution[] lifeLoss = new IDistribution[3]
            {
                    new Uniform(0, 0, 10),
                    new Uniform(0, 600000, 10),
                    new Uniform(0, 600000, 10)
            };
            UncertainPairedData stageLifeLoss = new UncertainPairedData(Stages, lifeLoss, lifeLossMetaData);
            List<UncertainPairedData> upd = new List<UncertainPairedData>();
            upd.Add(stageLifeLoss);

            Threshold threshold = new Threshold(0, convergenceCriteria, ThresholdEnum.DefaultExteriorStage, 150000);//do we want to access this through _results?
            ImpactAreaScenarioSimulation simulation = ImpactAreaScenarioSimulation.Builder(id)
                .WithFlowFrequency(flow_frequency)
                .WithFlowStage(flow_stage)
                .WithStageLifeLoss(upd)
                .WithAdditionalThreshold(threshold)
                .Build();
            ImpactAreaScenarioResults impactAreaScenarioResult = simulation.Compute(convergenceCriteria, computeIsDeterministic: true); //here we test compute, below we test preview compute 
            double actual = impactAreaScenarioResult.MeanExpectedAnnualConsequences(id, "LifeLoss", "LifeLoss",ConsequenceType.LifeLoss);
            double difference = expected - actual;
            double relativeDifference = Math.Abs(difference / expected);
            Assert.True(relativeDifference < .01);
        }

        [Theory]
        [InlineData(150000)]
        public void PreviewCompute_Test(double expectedEAD)
        {
            ConvergenceCriteria convergenceCriteria = new ConvergenceCriteria(minIterations: 1, maxIterations: 1);
            ContinuousDistribution flow_frequency = new Uniform(0, 100000, 1000);
            //create a stage distribution
            IDistribution[] stages = new IDistribution[2];
            for (int i = 0; i < 2; i++)
            {
                stages[i] = IDistributionFactory.FactoryUniform(0, 30 * i, 10);
            }
            UncertainPairedData flow_stage = new UncertainPairedData(Flows, stages, metaData);
            //create a damage distribution
            IDistribution[] damages = new IDistribution[3]
            {
                    new Uniform(0, 0, 10),
                    new Uniform(0, 600000, 10),
                    new Uniform(0, 600000, 10)
            };
            UncertainPairedData stage_damage = new UncertainPairedData(Stages, damages, metaData);
            List<UncertainPairedData> upd = new List<UncertainPairedData>();
            upd.Add(stage_damage);
            Threshold threshold = new Threshold(1, convergenceCriteria, ThresholdEnum.DefaultExteriorStage, 150000);
            ImpactAreaScenarioSimulation s = ImpactAreaScenarioSimulation.Builder(id)
                .WithFlowFrequency(flow_frequency)
                .WithFlowStage(flow_stage)
                .WithStageDamages(upd)
                .WithAdditionalThreshold(threshold)
                .Build();

            ImpactAreaScenarioResults results = s.PreviewCompute(); //here we test preview compute 
            double actual = results.MeanExpectedAnnualConsequences(id, damCat, assetCat);

            double difference = expectedEAD - actual;
            double relativeDifference = Math.Abs(difference / expectedEAD);
            Assert.True(relativeDifference < .01);
        }

        //This is a benchmark test. The expected result was obtained from the compute engine on 15 Nov 24. 
        [Theory]
        [InlineData(100, 121194.5159789352)]
        public void ComputeEAD_Iterations(int iterations, double expected)
        {

            ContinuousDistribution flow_frequency = new Uniform(0, 100000, 1000);
            //create a stage distribution
            IDistribution[] stages = new IDistribution[2];
            for (int i = 0; i < 2; i++)
            {
                stages[i] = IDistributionFactory.FactoryUniform(0, 30 * i, 10);
            }
            UncertainPairedData flow_stage = new UncertainPairedData(Flows, stages, metaData);
            //create a damage distribution
            IDistribution[] damages = new IDistribution[3]
            {
                    new Uniform(0, 0, 10),
                    new Uniform(0, 600000, 10),
                    new Uniform(0, 600000, 10)
            };
            UncertainPairedData stage_damage = new UncertainPairedData(Stages, damages, metaData);
            List<UncertainPairedData> upd = new List<UncertainPairedData>();
            upd.Add(stage_damage);
            ImpactAreaScenarioSimulation simulation = ImpactAreaScenarioSimulation.Builder(id)
                .WithFlowFrequency(flow_frequency)
                .WithFlowStage(flow_stage)
                .WithStageDamages(upd)
                .Build();
            ConvergenceCriteria convergenceCriteria = new ConvergenceCriteria(minIterations: iterations, maxIterations: iterations);
            ImpactAreaScenarioResults results = simulation.Compute(convergenceCriteria);
            double actual = results.MeanExpectedAnnualConsequences(id, damCat, assetCat);
            double difference = Math.Abs(actual - expected);
            double relativeDifference = difference / expected;
            double tolerance = 0.05;
            Assert.True(relativeDifference < tolerance);
        }

        [Theory]
        [InlineData(83333.33, 10.0d)]
        [InlineData(0.0, 400000.0d)] //top of levee elevation above all stages
        public void ComputeEAD_withLevee(double expected, double topOfLeveeElevation)
        {

            ContinuousDistribution flow_frequency = new Uniform(0, 100000, 1000);
            //create a stage distribution
            IDistribution[] stages = new IDistribution[2];
            for (int i = 0; i < 2; i++)
            {
                stages[i] = IDistributionFactory.FactoryUniform(0, 30 * i, 10);
            }
            UncertainPairedData flow_stage = new UncertainPairedData(Flows, stages, metaData);
            double epsilon = 0.0001;
            double[] leveestages = new double[] { 0.0d, topOfLeveeElevation - epsilon, topOfLeveeElevation };
            IDistribution[] leveefailprobs = new IDistribution[3];
            for (int i = 0; i < 2; i++)
            {
                leveefailprobs[i] = new Deterministic(0); //probability at the top must be 1
            }
            leveefailprobs[2] = new Deterministic(1);
            UncertainPairedData levee = new UncertainPairedData(leveestages, leveefailprobs, metaData);
            //create a damage distribution
            IDistribution[] damages = new IDistribution[3]
            {
                    new Uniform(0, 0, 10),
                    new Uniform(0, 600000, 10),
                    new Uniform(0, 600000, 10)
            };
            UncertainPairedData stage_damage = new UncertainPairedData(Stages, damages, metaData);
            List<UncertainPairedData> stageDamageList = new List<UncertainPairedData>();
            stageDamageList.Add(stage_damage);
            ImpactAreaScenarioSimulation simulation = ImpactAreaScenarioSimulation.Builder(id)
                .WithFlowFrequency(flow_frequency)
                .WithFlowStage(flow_stage)
                .WithLevee(levee, 100000.0d)
                .WithStageDamages(stageDamageList)
                .Build();
            ConvergenceCriteria convergencriteria = new ConvergenceCriteria(minIterations: 1, maxIterations: 1);
            ImpactAreaScenarioResults results = simulation.Compute(convergencriteria, computeIsDeterministic: true);
            double actual = results.MeanExpectedAnnualConsequences(id, damCat, assetCat);
            if (actual == 0) //handle assertion differently if EAD is zero
            {
                Assert.Equal(expected, actual, 0);
            }
            else
            {
                double difference = expected - actual;
                double relativeDifference = Math.Abs(difference / expected);
                double tolerance = 0.014;
                Assert.True(relativeDifference < tolerance);
            }

        }

        [Theory]
        [InlineData(0, true)]
        public void ComputeShouldReturnBlankResultsIfNoDamages(double expectedEAD, bool expectedZeroValued)
        {
            int impactAreaID = 1;
            int erl = 50;
            double[] exceedanceProabilities = new double[] { .5, .2, .1, .04, .02, .01, .005, .002 };
            double[] stagesForFrequency = new double[] { .001, .002, .003, .004, .005, .006, .007, .553 };
            CurveMetaData metaDataDefault = new CurveMetaData("x", "y", "name", damCat, assetCat);
            GraphicalUncertainPairedData graphicalUncertain = FrequencyUncertainPairedDataFactory.CreateFromLessSimple(exceedanceProabilities, stagesForFrequency, erl, metaDataDefault, true);
            double[] stagesForDamage = new double[] { 0.1, 0.2, 0.3, 0.4, 0.5, 0.6, 0.7, 0.8, 0.9, 1, 1.1, 1.2, 1.3, 1.4, 1.5, 1.6, 1.7, 1.8, 1.9, 2, 2.1 };

            IDistribution[] zeroDamageDistributions = new IDistribution[]
            {
                    new Normal(0,0),
                    new Normal(0,0),
                    new Normal(0,0),
                    new Normal(0,0),
                    new Normal(0,0),
                                new Normal(0,0),
                    new Normal(0,0),
                    new Normal(0,0),
                    new Normal(0,0),
                    new Normal(0,0),
                                new Normal(0,0),
                    new Normal(0,0),
                    new Normal(0,0),
                    new Normal(0,0),
                    new Normal(0,0),
                                new Normal(0,0),
                    new Normal(0,0),
                    new Normal(0,0),
                    new Normal(0,0),
                    new Normal(0,0),
                    new Normal(0,0)
            };
            UncertainPairedData zeroStageDamage = new UncertainPairedData(stagesForDamage, zeroDamageDistributions, metaDataDefault);
            List<UncertainPairedData> stageDamageList = new List<UncertainPairedData>();
            stageDamageList.Add(zeroStageDamage);

            int seed = 1234;

            ImpactAreaScenarioSimulation simulation = ImpactAreaScenarioSimulation.Builder(impactAreaID)
                .WithFrequencyStage(graphicalUncertain)
                .WithStageDamages(stageDamageList)
                .Build();
            ImpactAreaScenarioResults impactAreaScenarioResults = simulation.Compute(new ConvergenceCriteria(minIterations: 1001, maxIterations: 1100));
            double actualMeanEAD = impactAreaScenarioResults.MeanExpectedAnnualConsequences();
            Assert.Equal(expectedEAD, actualMeanEAD);
            bool actualHistogramZeroValued = impactAreaScenarioResults.GetSpecificHistogram(impactAreaID, damCat, assetCat).HistogramIsZeroValued;
            Assert.Equal(expectedZeroValued, actualHistogramZeroValued);
        }

        //Download Calculation in Excel at https://www.hec.usace.army.mil/fwlink/?linkid=total-risk-unit-test-data
        [Theory]
        [InlineData(100150.179)]
        public void TotalRiskShould(double expected)
        {
            string damCat = "RES";
            string assetCat = "Structure";
            CurveMetaData curveMetaData = new CurveMetaData(damageCategory: damCat, assetCategory: assetCat);

            ContinuousDistribution flowFrequency = new Uniform(0, 1000, 5);
            double[] flows = new double[] { 0, 250, 500, 750, 1000 };
            double[] stages = new double[] { 10, 11, 13, 17, 17.5 };
            IDistribution[] stageDistributions = new IDistribution[stages.Length];
            for (int i = 0; i < stages.Length; i++)
            {
                stageDistributions[i] = new Deterministic(stages[i]);
            }
            UncertainPairedData flowStage = new UncertainPairedData(flows, stageDistributions, curveMetaData);
            double[] failureDamage = new double[] { 0, 0, 14000, 150000, 500000 };
            IDistribution[] failureDamageDistributions = new IDistribution[stages.Length];
            for (int i = 0; i < failureDamage.Length; i++)
            {
                failureDamageDistributions[i] = new Deterministic(failureDamage[i]);
            }
            UncertainPairedData stageFailureDamage = new UncertainPairedData(stages, failureDamageDistributions, curveMetaData);
            List<UncertainPairedData> stageFailureDamageList = new List<UncertainPairedData>() { stageFailureDamage };
            double[] nonFailureDamage = new double[] { 0, 6000, 8000, 80000, 500000 };
            IDistribution[] nonFailureDamageDistributions = new IDistribution[stages.Length];
            for (int i = 0; i < nonFailureDamage.Length; i++)
            {
                nonFailureDamageDistributions[i] = new Deterministic(nonFailureDamage[i]);
            }
            UncertainPairedData stageNonFailureDamage = new UncertainPairedData(stages, nonFailureDamageDistributions, curveMetaData);
            List<UncertainPairedData> stageNonFailureDamageList = new List<UncertainPairedData>() { stageNonFailureDamage };
            double[] failureProbs = new double[] { 0, 0, 0.1, 0.8, 1 };
            IDistribution[] failureProbDistributions = new IDistribution[stages.Length];
            for (int i = 0; i < failureProbs.Length; i++)
            {
                failureProbDistributions[i] = new Deterministic(failureProbs[i]);
            }
            UncertainPairedData systemResponse = new UncertainPairedData(stages, failureProbDistributions, curveMetaData);
            ImpactAreaScenarioSimulation simulation = ImpactAreaScenarioSimulation.Builder(id)
                .WithFlowFrequency(flowFrequency)
                .WithFlowStage(flowStage)
                .WithStageDamages(stageFailureDamageList)
                .WithNonFailureStageDamage(stageNonFailureDamageList)
                .WithLevee(systemResponse, topOfLeveeElevation: 17) ///this doesn't matter since we have a system response curve. 
                .Build();

            ConvergenceCriteria convergenceCriteria = new ConvergenceCriteria(minIterations: 1, maxIterations: 1);
            ImpactAreaScenarioResults impactAreaScenarioResults = simulation.Compute(convergenceCriteria, new CancellationToken(), computeIsDeterministic: true);
            double actual = impactAreaScenarioResults.MeanExpectedAnnualConsequences(id, damCat, assetCat,ConsequenceType.Damage,RiskType.Total);
            double relativeTolerance = Math.Abs(expected - actual) / actual;
            Assert.True(relativeTolerance < 0.01);
        }

        private static UncertainPairedData DeterministicCurve(double[] xs, double[] ys, CurveMetaData metaData)
        {
            IDistribution[] distributions = new IDistribution[ys.Length];
            for (int i = 0; i < ys.Length; i++)
            {
                distributions[i] = new Deterministic(ys[i]);
            }
            return new UncertainPairedData(xs, distributions, metaData);
        }

        private const string RoleDamCat = "residential";
        private const string RoleAssetCat = "Structure";
        private static readonly double[] RoleStages = { 10, 11, 13, 17, 17.5 };
        private static readonly double[] RoleFlows = { 0, 250, 500, 750, 1000 };
        private static readonly double[] RoleDamages = { 0, 6000, 14000, 150000, 500000 };
        private static readonly double[] RoleFailureProbs = { 0, 0, 0.1, 0.8, 1 };

        private static ImpactAreaScenarioSimulation.SimulationBuilder RoleSimulationBuilder(int impactAreaID, CurveMetaData metaData)
        {
            ContinuousDistribution flowFrequency = new Uniform(0, 1000, 5);
            UncertainPairedData flowStage = DeterministicCurve(RoleFlows, RoleStages, metaData);
            return ImpactAreaScenarioSimulation.Builder(impactAreaID)
                .WithFlowFrequency(flowFrequency)
                .WithFlowStage(flowStage);
        }

        /// <summary>
        /// Stage damage results are keyed to RiskType.Fail internally, because ImpactAreaStageDamage creates every
        /// row that way before any scenario assigns the element a role. That key must not follow the function into
        /// the scenario compute. Handing one and the same function to both roles must therefore produce a Fail row
        /// and a Non_Fail row, weighted by the system response and its complement, which partition the undamped
        /// damage exactly.
        /// </summary>
        [Fact]
        public void StageDamageRiskTypeDoesNotFollowTheFunctionIntoTheScenarioCompute()
        {
            const int impactAreaID = 1;
            CurveMetaData metaData = new(damageCategory: RoleDamCat, assetCategory: RoleAssetCat);
            ConvergenceCriteria convergenceCriteria = new(minIterations: 1, maxIterations: 1);

            UncertainPairedData theSameFunction = DeterministicCurve(RoleStages, RoleDamages, metaData);
            UncertainPairedData systemResponse = DeterministicCurve(RoleStages, RoleFailureProbs, metaData);

            ImpactAreaScenarioSimulation simulation = RoleSimulationBuilder(impactAreaID, metaData)
                .WithStageDamages(new List<UncertainPairedData> { theSameFunction })
                .WithNonFailureStageDamage(new List<UncertainPairedData> { theSameFunction })
                .WithLevee(systemResponse, topOfLeveeElevation: 17)
                .Build();
            ImpactAreaScenarioResults results = simulation.Compute(convergenceCriteria, new CancellationToken(), computeIsDeterministic: true);

            List<RiskType> riskTypes = results.ConsequenceResults.ConsequenceResultList.Select(r => r.RiskType).ToList();
            Assert.Contains(RiskType.Fail, riskTypes);
            Assert.Contains(RiskType.Non_Fail, riskTypes);

            double fail = results.MeanExpectedAnnualConsequences(impactAreaID, RoleDamCat, RoleAssetCat, ConsequenceType.Damage, RiskType.Fail);
            double nonFail = results.MeanExpectedAnnualConsequences(impactAreaID, RoleDamCat, RoleAssetCat, ConsequenceType.Damage, RiskType.Non_Fail);
            Assert.True(fail > 0, $"expected a positive failure side, got {fail}");
            Assert.True(nonFail > 0, $"expected a positive non-failure side, got {nonFail}");

            //the same function with no system response is weighted by probability one, so the two sides of the
            //split have to add back up to it
            ImpactAreaScenarioSimulation noSystemResponse = RoleSimulationBuilder(impactAreaID, metaData)
                .WithStageDamages(new List<UncertainPairedData> { theSameFunction })
                .Build();
            double undamped = noSystemResponse
                .Compute(convergenceCriteria, new CancellationToken(), computeIsDeterministic: true)
                .MeanExpectedAnnualConsequences(impactAreaID, RoleDamCat, RoleAssetCat, ConsequenceType.Damage, RiskType.Total);

            Assert.Equal(undamped, fail + nonFail, 2);
        }

        /// <summary>
        /// Which risk type a stage damage function lands under is decided solely by the role the scenario assigns
        /// it, not by anything the function carries. Giving the real damage to one role and a zero curve to the
        /// other must leave the consequences under that role's risk type and nothing under the other.
        /// </summary>
        [Theory]
        [InlineData(true)]  //real damage assigned as the failure function
        [InlineData(false)] //real damage assigned as the non-failure function
        public void StageDamageIsKeyedByTheRoleTheScenarioAssigns(bool realDamageIsTheFailureFunction)
        {
            const int impactAreaID = 1;
            CurveMetaData metaData = new(damageCategory: RoleDamCat, assetCategory: RoleAssetCat);
            ConvergenceCriteria convergenceCriteria = new(minIterations: 1, maxIterations: 1);

            UncertainPairedData realDamage = DeterministicCurve(RoleStages, RoleDamages, metaData);
            UncertainPairedData zeroDamage = DeterministicCurve(RoleStages, new double[] { 0, 0, 0, 0, 0 }, metaData);
            UncertainPairedData systemResponse = DeterministicCurve(RoleStages, RoleFailureProbs, metaData);

            List<UncertainPairedData> failureFunctions = new() { realDamageIsTheFailureFunction ? realDamage : zeroDamage };
            List<UncertainPairedData> nonFailureFunctions = new() { realDamageIsTheFailureFunction ? zeroDamage : realDamage };

            ImpactAreaScenarioSimulation simulation = RoleSimulationBuilder(impactAreaID, metaData)
                .WithStageDamages(failureFunctions)
                .WithNonFailureStageDamage(nonFailureFunctions)
                .WithLevee(systemResponse, topOfLeveeElevation: 17)
                .Build();
            ImpactAreaScenarioResults results = simulation.Compute(convergenceCriteria, new CancellationToken(), computeIsDeterministic: true);

            double fail = results.MeanExpectedAnnualConsequences(impactAreaID, RoleDamCat, RoleAssetCat, ConsequenceType.Damage, RiskType.Fail);
            double nonFail = results.MeanExpectedAnnualConsequences(impactAreaID, RoleDamCat, RoleAssetCat, ConsequenceType.Damage, RiskType.Non_Fail);

            if (realDamageIsTheFailureFunction)
            {
                Assert.True(fail > 0, $"real damage was the failure function but the failure side was {fail}");
                Assert.Equal(0, nonFail, 6);
            }
            else
            {
                Assert.True(nonFail > 0, $"real damage was the non-failure function but the non-failure side was {nonFail}");
                Assert.Equal(0, fail, 6);
            }
        }
    }
}

