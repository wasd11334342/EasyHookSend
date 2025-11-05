namespace EasyhookSend
{
    partial class Form1
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.textBox1 = new System.Windows.Forms.TextBox();
            this.button1 = new System.Windows.Forms.Button();
            this.button2 = new System.Windows.Forms.Button();
            this.label1 = new System.Windows.Forms.Label();
            this.textBoxPacket = new System.Windows.Forms.TextBox();
            this.btnSendPacket = new System.Windows.Forms.Button();
            this.listBoxReceivedPackets = new System.Windows.Forms.ListBox();
            this.SuspendLayout();
            // 
            // textBox1
            // 
            this.textBox1.Location = new System.Drawing.Point(20, 18);
            this.textBox1.Name = "textBox1";
            this.textBox1.Size = new System.Drawing.Size(100, 22);
            this.textBox1.TabIndex = 6;
            this.textBox1.Text = "Enter PID";
            // 
            // button1
            // 
            this.button1.Location = new System.Drawing.Point(130, 18);
            this.button1.Name = "button1";
            this.button1.Size = new System.Drawing.Size(75, 21);
            this.button1.TabIndex = 5;
            this.button1.Text = "注入進程";
            this.button1.Click += new System.EventHandler(this.button1_Click);
            // 
            // button2
            // 
            this.button2.Enabled = false;
            this.button2.Location = new System.Drawing.Point(215, 18);
            this.button2.Name = "button2";
            this.button2.Size = new System.Drawing.Size(75, 21);
            this.button2.TabIndex = 4;
            this.button2.Text = "取消注入";
            this.button2.Click += new System.EventHandler(this.button2_Click);
            // 
            // label1
            // 
            this.label1.Location = new System.Drawing.Point(20, 46);
            this.label1.Name = "label1";
            this.label1.Size = new System.Drawing.Size(200, 21);
            this.label1.TabIndex = 3;

            // 
            // textBoxPacket
            // 
            this.textBoxPacket.Location = new System.Drawing.Point(20, 74);
            this.textBoxPacket.Name = "textBoxPacket";
            this.textBoxPacket.Size = new System.Drawing.Size(270, 22);
            this.textBoxPacket.TabIndex = 2;
            this.textBoxPacket.Text = "Enter packet data (text or hex)";
            // 
            // btnSendPacket
            // 
            this.btnSendPacket.Enabled = false;
            this.btnSendPacket.Location = new System.Drawing.Point(20, 102);
            this.btnSendPacket.Name = "btnSendPacket";
            this.btnSendPacket.Size = new System.Drawing.Size(75, 21);
            this.btnSendPacket.TabIndex = 1;
            this.btnSendPacket.Text = "發送封包";
            this.btnSendPacket.Click += new System.EventHandler(this.btnSendPacket_Click);
            // 
            // listBoxReceivedPackets
            // 
            this.listBoxReceivedPackets.FormattingEnabled = true;
            this.listBoxReceivedPackets.ItemHeight = 12;
            this.listBoxReceivedPackets.Location = new System.Drawing.Point(20, 129);
            this.listBoxReceivedPackets.Name = "listBoxReceivedPackets";
            this.listBoxReceivedPackets.Size = new System.Drawing.Size(270, 184);
            this.listBoxReceivedPackets.TabIndex = 0;
            // 
            // Form1
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(6F, 12F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(310, 323);
            this.Controls.Add(this.listBoxReceivedPackets);
            this.Controls.Add(this.btnSendPacket);
            this.Controls.Add(this.textBoxPacket);
            this.Controls.Add(this.label1);
            this.Controls.Add(this.button2);
            this.Controls.Add(this.button1);
            this.Controls.Add(this.textBox1);
            this.Name = "Form1";
            this.Text = "Socket Hook Tool";
            this.Load += new System.EventHandler(this.Form1_Load);
            this.ResumeLayout(false);
            this.PerformLayout();

        }

        private System.Windows.Forms.TextBox textBox1;
        private System.Windows.Forms.Button button1;
        private System.Windows.Forms.Button button2;
        private System.Windows.Forms.Label label1;
        private System.Windows.Forms.TextBox textBoxPacket;
        private System.Windows.Forms.Button btnSendPacket;
        private System.Windows.Forms.ListBox listBoxReceivedPackets;
    }
}