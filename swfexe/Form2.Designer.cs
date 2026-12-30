namespace swfexe
{
    partial class Form2
    {
        /// <summary>
        /// Required designer variable.
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// Clean up any resources being used.
        /// </summary>
        /// <param name="disposing">true if managed resources should be disposed; otherwise, false.</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code

        /// <summary>
        /// Required method for Designer support - do not modify
        /// the contents of this method with the code editor.
        /// </summary>
        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(Form2));
            this.windowWidthInput = new System.Windows.Forms.NumericUpDown();
            this.windowHeightInput = new System.Windows.Forms.NumericUpDown();
            this.windowWidthLabel = new System.Windows.Forms.Label();
            this.windowHeightLabel = new System.Windows.Forms.Label();
            this.okButton = new System.Windows.Forms.Button();
            this.cancelButton = new System.Windows.Forms.Button();
            this.renderWidthInput = new System.Windows.Forms.NumericUpDown();
            this.renderHeightInput = new System.Windows.Forms.NumericUpDown();
            this.scalingInput = new System.Windows.Forms.ComboBox();
            this.scalingLabel = new System.Windows.Forms.Label();
            this.windowSizeLabel = new System.Windows.Forms.Label();
            this.renderResolutionLabel = new System.Windows.Forms.Label();
            this.renderWidthLabel = new System.Windows.Forms.Label();
            this.renderHeightLabel = new System.Windows.Forms.Label();
            ((System.ComponentModel.ISupportInitialize)(this.windowWidthInput)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.windowHeightInput)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.renderWidthInput)).BeginInit();
            ((System.ComponentModel.ISupportInitialize)(this.renderHeightInput)).BeginInit();
            this.SuspendLayout();
            // 
            // windowWidthInput
            // 
            this.windowWidthInput.Location = new System.Drawing.Point(230, 80);
            this.windowWidthInput.Maximum = new decimal(new int[] {
            10000,
            0,
            0,
            0});
            this.windowWidthInput.Name = "windowWidthInput";
            this.windowWidthInput.Size = new System.Drawing.Size(120, 35);
            this.windowWidthInput.TabIndex = 0;
            // 
            // windowHeightInput
            // 
            this.windowHeightInput.Location = new System.Drawing.Point(230, 130);
            this.windowHeightInput.Maximum = new decimal(new int[] {
            10000,
            0,
            0,
            0});
            this.windowHeightInput.Name = "windowHeightInput";
            this.windowHeightInput.Size = new System.Drawing.Size(120, 35);
            this.windowHeightInput.TabIndex = 1;
            // 
            // windowWidthLabel
            // 
            this.windowWidthLabel.AutoSize = true;
            this.windowWidthLabel.Location = new System.Drawing.Point(67, 82);
            this.windowWidthLabel.Name = "windowWidthLabel";
            this.windowWidthLabel.Size = new System.Drawing.Size(80, 29);
            this.windowWidthLabel.TabIndex = 5;
            this.windowWidthLabel.Text = "Width:";
            // 
            // windowHeightLabel
            // 
            this.windowHeightLabel.AutoSize = true;
            this.windowHeightLabel.Location = new System.Drawing.Point(67, 132);
            this.windowHeightLabel.Name = "windowHeightLabel";
            this.windowHeightLabel.Size = new System.Drawing.Size(89, 29);
            this.windowHeightLabel.TabIndex = 6;
            this.windowHeightLabel.Text = "Height:";
            // 
            // okButton
            // 
            this.okButton.DialogResult = System.Windows.Forms.DialogResult.OK;
            this.okButton.Location = new System.Drawing.Point(55, 490);
            this.okButton.Name = "okButton";
            this.okButton.Size = new System.Drawing.Size(149, 53);
            this.okButton.TabIndex = 5;
            this.okButton.Text = "OK";
            this.okButton.UseVisualStyleBackColor = true;
            // 
            // cancelButton
            // 
            this.cancelButton.DialogResult = System.Windows.Forms.DialogResult.Cancel;
            this.cancelButton.Location = new System.Drawing.Point(217, 490);
            this.cancelButton.Name = "cancelButton";
            this.cancelButton.Size = new System.Drawing.Size(149, 53);
            this.cancelButton.TabIndex = 6;
            this.cancelButton.Text = "Cancel";
            this.cancelButton.UseVisualStyleBackColor = true;
            // 
            // renderWidthInput
            // 
            this.renderWidthInput.Location = new System.Drawing.Point(230, 365);
            this.renderWidthInput.Maximum = new decimal(new int[] {
            8192,
            0,
            0,
            0});
            this.renderWidthInput.Name = "renderWidthInput";
            this.renderWidthInput.Size = new System.Drawing.Size(120, 35);
            this.renderWidthInput.TabIndex = 3;
            // 
            // renderHeightInput
            // 
            this.renderHeightInput.Location = new System.Drawing.Point(230, 415);
            this.renderHeightInput.Maximum = new decimal(new int[] {
            8192,
            0,
            0,
            0});
            this.renderHeightInput.Name = "renderHeightInput";
            this.renderHeightInput.Size = new System.Drawing.Size(120, 35);
            this.renderHeightInput.TabIndex = 4;
            // 
            // scalingInput
            // 
            this.scalingInput.DropDownStyle = System.Windows.Forms.ComboBoxStyle.DropDownList;
            this.scalingInput.FormattingEnabled = true;
            this.scalingInput.Location = new System.Drawing.Point(72, 253);
            this.scalingInput.Name = "scalingInput";
            this.scalingInput.Size = new System.Drawing.Size(278, 37);
            this.scalingInput.TabIndex = 2;
            // 
            // scalingLabel
            // 
            this.scalingLabel.AutoSize = true;
            this.scalingLabel.Location = new System.Drawing.Point(37, 208);
            this.scalingLabel.Name = "scalingLabel";
            this.scalingLabel.TabIndex = 11;
            this.scalingLabel.Text = "Fullscreen Scaling Mode";
            // 
            // windowSizeLabel
            // 
            this.windowSizeLabel.AutoSize = true;
            this.windowSizeLabel.Location = new System.Drawing.Point(37, 35);
            this.windowSizeLabel.Name = "windowSizeLabel";
            this.windowSizeLabel.TabIndex = 7;
            this.windowSizeLabel.Text = "Window Size";
            // 
            // renderResolutionLabel
            // 
            this.renderResolutionLabel.AutoSize = true;
            this.renderResolutionLabel.Location = new System.Drawing.Point(37, 320);
            this.renderResolutionLabel.Name = "renderResolutionLabel";
            this.renderResolutionLabel.TabIndex = 8;
            this.renderResolutionLabel.Text = "Fullscreen Render Resolution";
            // 
            // renderWidthLabel
            // 
            this.renderWidthLabel.AutoSize = true;
            this.renderWidthLabel.Location = new System.Drawing.Point(67, 367);
            this.renderWidthLabel.Name = "renderWidthLabel";
            this.renderWidthLabel.TabIndex = 9;
            this.renderWidthLabel.Text = "Width:";
            // 
            // renderHeightLabel
            // 
            this.renderHeightLabel.AutoSize = true;
            this.renderHeightLabel.Location = new System.Drawing.Point(67, 417);
            this.renderHeightLabel.Name = "renderHeightLabel";
            this.renderHeightLabel.TabIndex = 10;
            this.renderHeightLabel.Text = "Height:";
            // 
            // Form2
            // 
            this.AcceptButton = this.okButton;
            this.AutoScaleDimensions = new System.Drawing.SizeF(14F, 29F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.AppWorkspace;
            this.CancelButton = this.cancelButton;
            this.ClientSize = new System.Drawing.Size(421, 578);
            this.ControlBox = false;
            this.Controls.Add(this.okButton);
            this.Controls.Add(this.cancelButton);
            this.Controls.Add(this.windowHeightLabel);
            this.Controls.Add(this.windowWidthLabel);
            this.Controls.Add(this.windowHeightInput);
            this.Controls.Add(this.windowWidthInput);
            this.Controls.Add(this.renderWidthInput);
            this.Controls.Add(this.renderHeightInput);
            this.Controls.Add(this.scalingInput);
            this.Controls.Add(this.scalingLabel);
            this.Controls.Add(this.windowSizeLabel);
            this.Controls.Add(this.renderResolutionLabel);
            this.Controls.Add(this.renderWidthLabel);
            this.Controls.Add(this.renderHeightLabel);
            this.FormBorderStyle = System.Windows.Forms.FormBorderStyle.None;
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Name = "Form2";
            this.ShowInTaskbar = false;
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterParent;
            this.Text = "Size";
            this.TopMost = true;
            ((System.ComponentModel.ISupportInitialize)(this.windowWidthInput)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.windowHeightInput)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.renderWidthInput)).EndInit();
            ((System.ComponentModel.ISupportInitialize)(this.renderHeightInput)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        private System.Windows.Forms.NumericUpDown windowWidthInput;
        private System.Windows.Forms.NumericUpDown windowHeightInput;
        private System.Windows.Forms.Label windowWidthLabel;
        private System.Windows.Forms.Label windowHeightLabel;
        private System.Windows.Forms.Button okButton;
        private System.Windows.Forms.Button cancelButton;
        private System.Windows.Forms.NumericUpDown renderWidthInput;
        private System.Windows.Forms.NumericUpDown renderHeightInput;
        public System.Windows.Forms.ComboBox scalingInput;
        private System.Windows.Forms.Label scalingLabel;
        private System.Windows.Forms.Label windowSizeLabel;
        private System.Windows.Forms.Label renderResolutionLabel;
        private System.Windows.Forms.Label renderWidthLabel;
        private System.Windows.Forms.Label renderHeightLabel;
    }
}