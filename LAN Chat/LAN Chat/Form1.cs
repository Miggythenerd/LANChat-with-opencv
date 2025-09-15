using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Net.Sockets;
using System.Net;
using System.IO;
using System.IO.Ports;

namespace LAN_Chat
{
    public partial class Form1 : Form
    {
        SerialPort port = new SerialPort("COM3", 9600);
        private TcpClient c;
        public StreamReader str;
        public StreamWriter stw;
        public string recieve;
        public string tosend;
        public DateTime t1 = DateTime.Now;
        int a = 0;

        public Form1()
        {
            InitializeComponent();

            IPAddress[] localIP = Dns.GetHostAddresses(Dns.GetHostName());
            foreach (IPAddress address in localIP)
            {
                if (address.AddressFamily == AddressFamily.InterNetwork)
                {
                    IP1.Text = address.ToString();
                }
            }
        }

        private void start_Click(object sender, EventArgs e)
        {
            TcpListener listen = new TcpListener(IPAddress.Any, int.Parse(Port1.Text));
            listen.Start();
            c = listen.AcceptTcpClient();
            str = new StreamReader(c.GetStream());
            stw = new StreamWriter(c.GetStream());
            stw.AutoFlush = true;
            backgroundWorker1.RunWorkerAsync();
            backgroundWorker2.WorkerSupportsCancellation = true;
        }

        private void connect_Click(object sender, EventArgs e)
        {
            c = new TcpClient();
            IPEndPoint ipend = new IPEndPoint(IPAddress.Parse(IP2.Text), int.Parse(Port2.Text));
            c.Connect(ipend);

            try
            {
                ChatBox.AppendText("Server Connect " + Environment.NewLine + t1 + Environment.NewLine);
                stw = new StreamWriter(c.GetStream());
                str = new StreamReader(c.GetStream());
                stw.AutoFlush = true;
                backgroundWorker1.RunWorkerAsync();
                backgroundWorker2.WorkerSupportsCancellation = true;
            }
            catch (Exception f)
            {
                MessageBox.Show(f.Message.ToString());
            }
        }

        private void backgroundWorker1_DoWork(object sender, DoWorkEventArgs e)
        {
            while (c.Connected)
            {
                try
                {
                    recieve = str.ReadLine();

                    this.ChatBox.Invoke(new MethodInvoker(delegate ()
                    {
                        // Check if the incoming message is a number (servo angle from Python)
                        if (int.TryParse(recieve, out int servoAngle))
                        {
                            ChatBox.AppendText("Python Servo Angle: " + servoAngle + Environment.NewLine);

                            // Forward angle to Arduino
                            if (port.IsOpen)
                            {
                                port.WriteLine(servoAngle.ToString());
                            }
                        }
                        else
                        {
                            // Normal chat message
                            ChatBox.AppendText("You: " + recieve + Environment.NewLine);
                        }
                    }));

                    recieve = "";
                }
                catch (Exception f)
                {
                    MessageBox.Show(f.Message.ToString());
                }
            }
        }

        private void backgroundWorker2_DoWork(object sender, DoWorkEventArgs e)
        {
            if (c.Connected)
            {
                stw.WriteLine(tosend);
                this.ChatBox.Invoke(new MethodInvoker(delegate ()
                {
                    ChatBox.AppendText("Me: " + tosend + Environment.NewLine);
                }));
            }
            else
            {
                MessageBox.Show("Failed.");
            }
            backgroundWorker2.CancelAsync();
        }

        private void Send_Click(object sender, EventArgs e)
        {
            if (message.Text != " ")
            {
                tosend = message.Text;
                backgroundWorker2.RunWorkerAsync();
            }
            message.Text = " ";
        }

        private void saveToolStripMenuItem_Click(object sender, EventArgs e)
        {
            SaveFileDialog sfd1 = new SaveFileDialog
            {
                DefaultExt = "txt",
                Filter = "Text files (*.txt)|*.txt"
            };

            if (sfd1.ShowDialog() == DialogResult.OK)
            {
                string fn = $"ChatLog_{DateTime.Now:yyyyMMddHHmm}.txt";
                string fpath = Path.Combine(Path.GetDirectoryName(sfd1.FileName), fn);
                File.WriteAllText(fpath, ChatBox.Text);
            }
        }

        private void button1_Click(object sender, EventArgs e)
        {
            if (a == 0)
            {
                port.Open();
                button1.Text = "Disconnect";
                a = 1;

                // Send what's in textbox1 to Arduino
                if (!string.IsNullOrWhiteSpace(textBox1.Text))
                {
                    port.WriteLine(textBox1.Text);
                }
            }
            else
            {
                port.Close();
                button1.Text = "Connect";
                a = 0;
            }
        }
    }
}
