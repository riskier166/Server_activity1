using System.Net;
using System.Net.Sockets;
using System.Text;

namespace server
{
    public partial class Form1 : Form
    {
        public Form1()
        {
            InitializeComponent();
        }

        private void form_is_closing(object sender, FormClosingEventArgs e)
        {
            UIavilable = false;
            disconnectServer();
        }

        // UI handler functions
        bool UIavilable = true;
        private void clearTextboxFromSubprocess(RichTextBox textBox)
        {
            if (UIavilable)
            {
                Invoke(new MethodInvoker(() =>
                {
                    textBox.Text = "";
                }));
            }
        }
        private void write2TextboxFromSubprocess(RichTextBox textBox, string text)
        {
            if (UIavilable)
            {
                Invoke(new MethodInvoker(() =>
                {
                    if (UIavilable) textBox.Text += "\n" + text;
                }));
            }
        }
        private void enableButtonFromSubprocess(Button button)
        {
            if (UIavilable)
            {
                Invoke(new MethodInvoker(() =>
                {
                    button.Enabled = true;
                }));
            }
        }
        private void disableButtonFromSubprocess(Button button)
        {
            if (UIavilable)
            {
                Invoke(new MethodInvoker(() =>
                {
                    button.Enabled = false;
                }));
            }
        }

        //server functions
        private TcpListener server = null; //Socket listener (listen for connections)
        private List<TcpClient> clients = new List<TcpClient> { }; // List representing CLIENTS 
        bool keepConnections = true; //Switch to disconnect everything
        private void ListenConnections()
        {
            try // To avoid errors 
            {
                server = new TcpListener(IPAddress.Any, 10001); //10001 Port we are using // For closed applications use above 10000 
                server.Start();
                keepConnections = true;
                disableButtonFromSubprocess(button1); //To not be connecting again and again 
                // Check if there's a pending connection before accepting
                while (keepConnections) //
                {
                    if (server.Pending()) // If client, accept client and start a new thread to handle messages
                    {
                        TcpClient client = server.AcceptTcpClient();
                        Thread clientTask = new Thread(new ParameterizedThreadStart(HandleMessages)); //Handles the client 
                        clients.Add(client);
                        clientTask.Start(client); //Start Threat for client 
                    }
                    else
                    {
                        Thread.Sleep(100); // Sleep briefly to avoid high CPU usage
                    }
                }
            }
            catch (Exception ex) //Takes error and prints it to the textbox
            {
                write2TextboxFromSubprocess(richTextBox1, "Connection ERROR: " + ex.Message); // Writes error to textbox
            }
            //finally
            try
            {
                Thread.Sleep(1000);//allow disconnections
                clients.Clear();
                if (server != null) server.Stop(); //
                enableButtonFromSubprocess(button1); // Re-enables the connect button 
            }
            catch (Exception ex)
            {
                write2TextboxFromSubprocess(richTextBox1, "Disconnect ERROR:" + ex.Message);
            }
        }
        private void HandleMessages(object obj)
        {
            string client_name = "";
            write2TextboxFromSubprocess(richTextBox1, "New Client"); // To notice a new client is in 
            // Cast object back to TcpClient
            TcpClient client = (TcpClient)obj;
            // Read data from the client
            NetworkStream stream = client.GetStream(); //Communication stream with client
            try
            {
                while (keepConnections && client != null && client.Connected)  // Keep reading messages
                {
                    if (!stream.DataAvailable) // Avoid blocking if no data is present
                    {
                        Thread.Sleep(100); // If not Data, sleep 100ms
                        continue;
                    }
                    byte[] buffer = new byte[1024]; //If there is data , read it into a buffer
                    int bytesRead = stream.Read(buffer, 0, buffer.Length);
                    if (bytesRead == 0) break; // content is empty, client disconnected

                    string message = Encoding.UTF8.GetString(buffer, 0, bytesRead);
                    string[] array = message.Split(",");
                    write2TextboxFromSubprocess(richTextBox1, $"Client {array[0]} just arrived. \n And is interested in {array[1]}"); // Print message to textbox
                    byte[] bytes2send = Encoding.UTF8.GetBytes(message);
                    foreach (TcpClient c in clients) // Send response to all clients
                    {
                        try
                        {
                            NetworkStream stream2 = c.GetStream();
                            stream2.Write(bytes2send);
                        }
                        catch (Exception ex) { }
                    }

                    stream.Write(bytes2send); // Send response back to client
                }
                if (client != null && client.Connected)
                {
                    client.Close();
                }
            }
            catch (Exception ex) //End process if there is an error and print it to the textbox
            {
                write2TextboxFromSubprocess(richTextBox1, "Client ERROR: " + ex.Message);
            }

        }
        private void disconnectServer()
        {
            keepConnections = false;
        }

        private void button2_Click(object sender, EventArgs e)
        {
            disconnectServer();
        }

        private void button1_Click(object sender, EventArgs e)
        {
            Thread listener = new Thread(ListenConnections); //subprocess 
            listener.Start();
        }

        private void richTextBox1_TextChanged(object sender, EventArgs e)
        {

        }
    }
}
