using HEC.FDA.ViewModel.FrequencyRelationships;
using HEC.FDA.ViewModel.FrequencyRelationships.FrequencyEditor;
using HEC.FDA.Model.paireddata;
using HEC.FDA.ViewModel.TableWithPlot.Rows;
using System.Linq;
using System.Xml.Linq;
using Xunit;

namespace HEC.FDA.ViewModelTest
{
    [Trait("RunsOn", "Remote")]
    public class FrequencyElementShould
    {
        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void GraphicalFrequencyUsesFactoryBeforeAndAfterSaving(bool useFlow)
        {
            double[] probabilities = { .5, .1, .01 };
            double[] values = { 10, 20, 30 };
            FrequencyEditorVM editor = new() { IsGraphical = true };
            GraphicalVM graphical = editor.MyGraphicalVM;
            graphical.UseFlow = useFlow;
            graphical.EquivalentRecordLength = 50;
            graphical.InputDataProvider.Data.Clear();
            for (int i = 0; i < probabilities.Length; i++)
            {
                graphical.InputDataProvider.Data.Add(new DeterministicRow(probabilities[i], values[i], true));
            }
            FrequencyElement original = new("Frequency", "", "", 9, editor);
            FrequencyElement restored = new(original.ToXML(), 9);
            HEC.FDA.ModelTest.Helpers.LegacyGraphicalUncertainPairedData reference = new(probabilities, values, 50,
                new CurveMetaData("Reference"), usingStagesNotFlows: !useFlow);

            foreach (FrequencyElement element in new[] { original, restored })
            {
                Assert.False(element.IsAnalytical);
                Assert.Equal(useFlow, element.GraphicalUsesFlow);
                GraphicalUncertainPairedData frequency = element.GraphicalFrequency;
                Assert.Equal(!useFlow, frequency.UsingStagesNotFlows);
                UncertainPairedData actual = frequency;
                Assert.Equal(UncertainPairedDataSamplingMode.SplitTopAndBottomMonotonicity, actual.SamplingMode);
                foreach (double probability in new[] { .025, .5, .975 })
                {
                    PairedData expectedCurve = reference.SamplePairedData(probability);
                    PairedData actualCurve = actual.SamplePairedData(probability);
                    Assert.Equal(expectedCurve.Xvals.ToArray(), actualCurve.Xvals.ToArray());
                    Assert.Equal(expectedCurve.Yvals.ToArray(), actualCurve.Yvals.ToArray());
                }
            }

            GraphicalVM restoredEditor = new(restored.FrequencyEditorXML.Element("GraphicalVM"));
            Assert.Equal(50, restoredEditor.EquivalentRecordLength);
            Assert.Equal(probabilities, restoredEditor.InputDataProvider.Xs);
            Assert.Equal(values, restoredEditor.InputDataProvider.Ys);
        }

        [Fact]
        public void WriteAndReadXML()
        {
            //arrange
            int id = 9;
            FrequencyEditorVM ogVM = new FrequencyEditorVM();
            ogVM.IsGraphical = true;
            FrequencyElement ogElem = new FrequencyElement("test", "lastEdit", "desc", id, ogVM);
            XElement elemXML = ogElem.ToXML();

            //act
            FrequencyElement elem2 = new FrequencyElement(elemXML, id);

            //assert
            Assert.True(ogElem.IsAnalytical == elem2.IsAnalytical);
        }
    }
}
