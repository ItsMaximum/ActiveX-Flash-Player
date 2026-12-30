using System.Drawing;
using System.Windows.Forms;

namespace swfexe
{
    public partial class Form2 : Form
    {
        public Form2()
        {
            InitializeComponent();
            scalingInput.Items.AddRange(new object[] { ScalingMode.Smooth, ScalingMode.Integer });
        }

        public Size WindowSize
        {
            get { return new Size((int)windowWidthInput.Value, (int)windowHeightInput.Value); }
            set
            {
                windowWidthInput.Value = value.Width;
                windowHeightInput.Value = value.Height;
            }
        }

        // Raises the size if it is lower.
        public Size MinimumWindowSize
        {
            set
            {
                windowWidthInput.Minimum = value.Width;
                windowHeightInput.Minimum = value.Height;
            }
        }

        public ScalingMode ScalingMode
        {
            get { return (ScalingMode)scalingInput.SelectedItem; }
            set { scalingInput.SelectedItem = value; }
        }

        public Size RenderResolution
        {
            get { return new Size((int)renderWidthInput.Value, (int)renderHeightInput.Value); }
            set
            {
                renderWidthInput.Value = value.Width;
                renderHeightInput.Value = value.Height;
            }
        }

        public Size MinimumRenderResolution
        {
            set
            {
                renderWidthInput.Minimum = value.Width;
                renderHeightInput.Minimum = value.Height;
            }
        }
    }
}
