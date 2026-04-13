using System.Drawing;
using System.Windows.Forms;

namespace ImageRenderControl
{
    partial class VisionDisplayControl
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary>
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this.ContentLabel = new System.Windows.Forms.Label();
            this.MVDRender = new VisionDesigner.MVDRenderActivex();
            this.SuspendLayout();
            // 
            // ContentLabel
            // 
            this.ContentLabel.AutoSize = true;
            this.ContentLabel.Location = new System.Drawing.Point(10, 10);
            this.ContentLabel.Name = "ContentLabel";
            this.ContentLabel.Size = new System.Drawing.Size(0, 12);
            this.ContentLabel.TabIndex = 1;
            // 
            // MVDRender
            // 
            this.MVDRender.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(0)))), ((int)(((byte)(0)))), ((int)(((byte)(0)))));
            this.MVDRender.Dock = System.Windows.Forms.DockStyle.Fill;
            this.MVDRender.EnableRetainShape = false;
            this.MVDRender.InteractType = VisionDesigner.MVDRenderInteractType.Standard;
            this.MVDRender.InterpolationMode = VisionDesigner.MVD_INTERPOLATION_MODE.MvdNearestNeighbor;
            this.MVDRender.Location = new System.Drawing.Point(0, 0);
            this.MVDRender.MenuLanguage = VisionDesigner.MVDRenderMenuLangType.Default;
            this.MVDRender.Name = "MVDRender";
            this.MVDRender.Size = new System.Drawing.Size(969, 595);
            this.MVDRender.TabIndex = 0;
            // 
            // VisionDisplayControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.SystemColors.Window;
            this.Controls.Add(this.ContentLabel);
            this.Controls.Add(this.MVDRender);
            this.ForeColor = System.Drawing.SystemColors.ControlLight;
            this.Name = "VisionDisplayControl";
            this.Size = new System.Drawing.Size(969, 595);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        #endregion

        public VisionDesigner.MVDRenderActivex MVDRender;
        public System.Windows.Forms.Label ContentLabel;

    }
}
