using HEC.FDA.Model.paireddata;
using Statistics;
using Statistics.Distributions;
using System;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace HEC.FDA.ModelTest.unittests
{
    [Trait("RunsOn", "Remote")]
    public class UncertainPairedDataSerializationTests
    {
        [Fact]
        public void XmlWithoutSamplingModeRetainsDefaultSampling()
        {
            XElement xml = XElement.Parse("""
                <UncertainPairedData Ordinate_Count="2">
                  <CurveMetaData XLabel="x" YLabel="y" Name="Legacy curve" DamCat="unassigned" AssetCat="unassigned" IsNull="false" />
                  <Coordinates>
                    <Coordinate><X Value="0.1" /><Deterministic Value="3" SampleSize="1" Truncated="false" /></Coordinate>
                    <Coordinate><X Value="0.9" /><Deterministic Value="1" SampleSize="1" Truncated="false" /></Coordinate>
                  </Coordinates>
                </UncertainPairedData>
                """);

            UncertainPairedData curve = UncertainPairedData.ReadFromXML(xml);

            Assert.Equal(UncertainPairedDataSamplingMode.BottomUpMonotonicity, curve.SamplingMode);
            Assert.Equal(new[] { 3.0, 3.0 }, curve.SamplePairedData(.975).Yvals.ToArray());
            Assert.Null(curve.WriteToXML().Attribute("SamplingMode"));
        }

        [Theory]
        [InlineData("Normal")]
        [InlineData("LogNormal")]
        [InlineData("Triangular")]
        [InlineData("Uniform")]
        [InlineData("Deterministic")]
        public void ManualGraphicalCurveRoundTripPreservesDistributionsAndSampling(string family)
        {
            ContinuousDistribution[] distributions = family switch
            {
                "Normal" => new ContinuousDistribution[] { new Normal(10, 2), new Normal(20, 8) },
                "LogNormal" => new ContinuousDistribution[] { new LogNormal(Math.Log(10), .2), new LogNormal(Math.Log(20), .8) },
                "Triangular" => new ContinuousDistribution[] { new Triangular(8, 10, 16), new Triangular(9, 20, 36) },
                "Uniform" => new ContinuousDistribution[] { new Uniform(8, 12), new Uniform(9, 31) },
                "Deterministic" => new ContinuousDistribution[] { new Deterministic(10), new Deterministic(20) },
                _ => throw new ArgumentException(nameof(family))
            };
            UncertainPairedData original = FrequencyUncertainPairedDataFactory.CreateFromManualUncertainty(
                new[] { .5, .01 }, distributions, new CurveMetaData("Non-exceedance probability", "Stage", family), true);

            XElement xml = original.WriteToXML();
            Assert.Equal("SplitTopAndBottomMonotonicity", xml.Attribute("SamplingMode")?.Value);
            UncertainPairedData restored = UncertainPairedData.ReadFromXML(XElement.Parse(xml.ToString()));

            Assert.Equal(UncertainPairedDataSamplingMode.SplitTopAndBottomMonotonicity, restored.SamplingMode);
            Assert.True(original.Equals(restored));
            Assert.Equal(original.Xvals, restored.Xvals);
            Assert.Equal(original.Yvals.Length, restored.Yvals.Length);
            for (int i = 0; i < original.Yvals.Length; i++)
            {
                Assert.Equal(original.Yvals[i].GetType(), restored.Yvals[i].GetType());
                Assert.True(XNode.DeepEquals(original.Yvals[i].ToXML(), restored.Yvals[i].ToXML()));
            }
            foreach (double probability in new[] { .025, .5, .975 })
            {
                Assert.Equal(original.SamplePairedData(probability).Yvals.ToArray(),
                    restored.SamplePairedData(probability).Yvals.ToArray());
            }
            Assert.Equal(original.SamplePairedData(-1, true).Yvals.ToArray(), restored.SamplePairedData(-1, true).Yvals.ToArray());
            original.GenerateRandomNumbers(1234, 8);
            restored.GenerateRandomNumbers(1234, 8);
            for (int i = 0; i < 8; i++)
            {
                Assert.Equal(original.SamplePairedData(i, false).Yvals.ToArray(), restored.SamplePairedData(i, false).Yvals.ToArray());
            }
        }

        [Theory]
        [InlineData("FutureMode")]
        [InlineData("99")]
        [InlineData("")]
        public void UnknownSamplingModeIsRejected(string samplingMode)
        {
            UncertainPairedData curve = new(new[] { .1, .9 },
                new IDistribution[] { new Deterministic(1), new Deterministic(2) }, new CurveMetaData("Curve"));
            XElement xml = curve.WriteToXML();
            xml.SetAttributeValue("SamplingMode", samplingMode);

            Assert.Throws<FormatException>(() => UncertainPairedData.ReadFromXML(xml));
        }

        [Fact]
        public void EqualityDistinguishesSamplingModes()
        {
            double[] probabilities = { .1, .9 };
            IDistribution[] distributions = { new Deterministic(3), new Deterministic(1) };
            CurveMetaData metadata = new("Curve");
            UncertainPairedData ordinary = new(probabilities, distributions, metadata);
            UncertainPairedData graphical = new(probabilities, distributions, metadata, UncertainPairedDataSamplingMode.SplitTopAndBottomMonotonicity);

            Assert.False(ordinary.Equals(graphical));
            Assert.False(graphical.Equals(ordinary));
            Assert.True(ordinary.Equals(UncertainPairedData.ReadFromXML(ordinary.WriteToXML())));
            Assert.True(graphical.Equals(UncertainPairedData.ReadFromXML(graphical.WriteToXML())));
        }

        [Fact]
        public void NullCurveRetainsItsXmlAndEqualityBehavior()
        {
            UncertainPairedData original = new();
            XElement xml = original.WriteToXML();
            UncertainPairedData restored = UncertainPairedData.ReadFromXML(xml);

            Assert.Null(xml.Attribute("SamplingMode"));
            Assert.Null(xml.Element("Coordinates"));
            Assert.True(restored.IsNull);
            Assert.Equal(UncertainPairedDataSamplingMode.BottomUpMonotonicity, restored.SamplingMode);
            Assert.True(original.Equals(restored));
        }
    }
}
