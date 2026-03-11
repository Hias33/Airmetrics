using System;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using MQTTnet;
using MQTTnet.Client;
using MQTTnet.Client.Options;
using Npgsql;
using Microsoft.Extensions.Configuration;

class Program
{
    static async Task Main()
    {
        // Konfiguration laden
       
        string connString = m_config.GetConnectionString("PostgreSQL");
        string raspIP = m_config.GetConnectionString("RaspIP");

        int counter = 0;

        NpgsqlConnection conn = new NpgsqlConnection(connString);
        await conn.OpenAsync();

        MqttFactory factory = new MqttFactory();
        IMqttClient mqttClient = factory.CreateMqttClient();

        IMqttClientOptions options = new MqttClientOptionsBuilder()
            .WithClientId("AirMetricsClient")
            .WithTcpServer(raspIP, 1883)
            .Build();

        // Verbindung hergestellt
        mqttClient.UseConnectedHandler(async e =>
        {
            Console.WriteLine("MQTT verbunden.");
            await mqttClient.SubscribeAsync(new MqttTopicFilterBuilder()
                .WithTopic("raumklima/sensor1")
                .Build());
        });

        // Nachricht empfangen
        mqttClient.UseApplicationMessageReceivedHandler(async e =>
        {
            counter++;
            Console.WriteLine("Counter: " + counter);

            if (counter % 6 == 0)
            {
                try
                {
                    string payload = Encoding.UTF8.GetString(e.ApplicationMessage.Payload);
                    SensorData data = JsonSerializer.Deserialize<SensorData>(payload);

                    if (data != null)
                    {
                        Console.WriteLine("Daten speichern...");

                        NpgsqlCommand cmd = new NpgsqlCommand(
                            "INSERT INTO airmetrics (temperature, humidity) VALUES (@t, @h)",
                            conn
                        );

                        cmd.Parameters.AddWithValue("t", data.temperature);
                        cmd.Parameters.AddWithValue("h", data.humidity);

                        await cmd.ExecuteNonQueryAsync();

                        Console.WriteLine($"Gespeichert: {data.temperature}°C, {data.humidity}%");
                    }
                    else
                    {
                        Console.WriteLine("Daten sind leer!");
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("Fehler beim Verarbeiten der Nachricht: " + ex.Message);
                }
            }
        });

        await mqttClient.ConnectAsync(options);
        Console.WriteLine("Warte auf MQTT-Daten...");

        await Task.Delay(-1);
    }

    private async Task SetupConfig()
    {
        m_config = new ConfigurationBuilder()
            .SetBasePath(AppContext.BaseDirectory)
            .AddJsonFile("appsettings.json", optional: false, reloadOnChange: true)
            .Build();
    }

    private static IConfiguration m_config;

    public class SensorData
    {
        public double temperature { get; set; }
        public double humidity { get; set; }
    }
}
