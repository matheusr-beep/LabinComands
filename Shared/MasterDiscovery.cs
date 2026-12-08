using System;
using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace LabComandos
{
    public sealed class MasterPresence
    {
        public long Timestamp { get; set; }
        public string Nonce { get; set; }
        public string Signature { get; set; }
    }

    // Descoberta autenticada do Master. Envia broadcast global e broadcast
    // direcionado de cada interface IPv4 ativa, para redes que filtram 255.255.255.255.
    public static class MasterDiscovery
    {
        public const int Port = 45982;
        public const int IntervalMilliseconds = 5000;
        static readonly JavaScriptSerializer Json = new JavaScriptSerializer();

        static string Sign(long timestamp, string nonce, string clientKey)
        {
            string value = "LabComandos/MasterPresence/v1\n" + timestamp + "\n" + nonce;
            using (var h = new HMACSHA256(Encoding.UTF8.GetBytes(clientKey ?? "")))
                return Convert.ToBase64String(h.ComputeHash(Encoding.UTF8.GetBytes(value)));
        }

        public static string CreateAnnouncement(string masterSecret)
        {
            long timestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string nonce = Guid.NewGuid().ToString("N");
            string key = Protocol.DeriveClientKey(masterSecret);
            return Json.Serialize(new MasterPresence { Timestamp = timestamp, Nonce = nonce, Signature = Sign(timestamp, nonce, key) });
        }

        public static bool ValidateAnnouncement(string payload, string clientKey)
        {
            string reason;
            return TryValidateAnnouncement(payload, clientKey, out reason);
        }

        // Retorna o motivo da rejeição sem registrar o conteúdo do pacote ou qualquer chave.
        public static bool TryValidateAnnouncement(string payload, string clientKey, out string reason)
        {
            reason = "motivo não identificado";
            try
            {
                if (string.IsNullOrWhiteSpace(payload)) { reason = "pacote vazio"; return false; }
                if (payload.Length > 4096) { reason = "pacote excede 4096 caracteres"; return false; }
                if (string.IsNullOrWhiteSpace(clientKey)) { reason = "chave do Cliente ausente"; return false; }
                MasterPresence presence;
                try { presence = Json.Deserialize<MasterPresence>(payload); }
                catch (Exception ex) { reason = "JSON inválido (" + ex.GetType().Name + "): " + ex.Message; return false; }
                if (presence == null) { reason = "objeto de presença vazio"; return false; }
                if (string.IsNullOrWhiteSpace(presence.Nonce) || presence.Nonce.Length > 128) { reason = "nonce ausente ou inválido"; return false; }
                if (string.IsNullOrWhiteSpace(presence.Signature) || presence.Signature.Length > 128) { reason = "assinatura ausente ou inválida"; return false; }
                long now = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
                if (presence.Timestamp < now - 60 || presence.Timestamp > now + 60)
                { reason = "timestamp fora da janela de 60 segundos; diferença=" + (presence.Timestamp - now) + "s"; return false; }
                byte[] actual;
                byte[] expected;
                try
                {
                    actual = Convert.FromBase64String(presence.Signature);
                    expected = Convert.FromBase64String(Sign(presence.Timestamp, presence.Nonce, clientKey));
                }
                catch (FormatException ex) { reason = "assinatura Base64 inválida: " + ex.Message; return false; }
                if (actual.Length != expected.Length) { reason = "tamanho da assinatura diferente do esperado"; return false; }
                int diff = 0;
                for (int i = 0; i < actual.Length; i++) diff |= actual[i] ^ expected[i];
                if (diff != 0) { reason = "assinatura HMAC não confere (possível chave diferente entre Master e Cliente)"; return false; }
                reason = "assinatura autenticada";
                return true;
            }
            catch (Exception ex)
            {
                reason = "exceção durante validação (" + ex.GetType().Name + "): " + ex.Message;
                return false;
            }
        }

        static List<IPAddress> GetBroadcastAddresses()
        {
            var result = new List<IPAddress>();
            var addresses = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            addresses.Add(IPAddress.Broadcast.ToString());
            NetworkInterface[] interfaces;
            try { interfaces = NetworkInterface.GetAllNetworkInterfaces(); }
            catch { interfaces = new NetworkInterface[0]; }
            foreach (var ni in interfaces)
            {
                try
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                    foreach (var unicast in ni.GetIPProperties().UnicastAddresses)
                    {
                        if (unicast.Address == null || unicast.Address.AddressFamily != AddressFamily.InterNetwork || unicast.IPv4Mask == null) continue;
                        byte[] ip = unicast.Address.GetAddressBytes();
                        byte[] mask = unicast.IPv4Mask.GetAddressBytes();
                        if (ip.Length != 4 || mask.Length != 4) continue;
                        byte[] broadcast = new byte[4];
                        for (int i = 0; i < 4; i++) broadcast[i] = (byte)(ip[i] | (byte)~mask[i]);
                        var address = new IPAddress(broadcast);
                        if (!IPAddress.IsLoopback(address) && addresses.Add(address.ToString())) result.Add(address);
                    }
                }
                catch { }
            }
            // O broadcast global também é enviado, inclusive quando não há interface identificável.
            result.Insert(0, IPAddress.Broadcast);
            return result;
        }

        public static async Task BroadcastLoopAsync(string masterSecret, CancellationToken token, Action<string> diagnostic)
        {
            // Mantém um único socket UDP aberto durante todo o ciclo. Na versão anterior,
            // o socket era criado e descartado a cada 5 segundos, tornando o diagnóstico
            // por PID praticamente impossível e escondendo falhas de inicialização/envio.
            while (!token.IsCancellationRequested)
            {
                UdpClient udp = null;
                try
                {
                    udp = new UdpClient(AddressFamily.InterNetwork);
                    udp.EnableBroadcast = true;
                    udp.Client.Bind(new IPEndPoint(IPAddress.Any, 0));
                    int sourcePort = ((IPEndPoint)udp.Client.LocalEndPoint).Port;
                    if (diagnostic != null) diagnostic("Descoberta UDP: socket aberto em 0.0.0.0:" + sourcePort + ". Destino: UDP " + Port + ".");

                    bool firstCycle = true;
                    while (!token.IsCancellationRequested)
                    {
                        byte[] payload = Encoding.UTF8.GetBytes(CreateAnnouncement(masterSecret));
                        List<IPAddress> destinations = GetBroadcastAddresses();
                        int sent = 0, failed = 0;
                        string firstError = null;
                        foreach (var address in destinations)
                        {
                            if (token.IsCancellationRequested) break;
                            try
                            {
                                await udp.SendAsync(payload, payload.Length, new IPEndPoint(address, Port)).ConfigureAwait(false);
                                sent++;
                            }
                            catch (Exception ex)
                            {
                                failed++;
                                if (firstError == null) firstError = address + ": " + ex.Message;
                            }
                        }
                        if (firstCycle && diagnostic != null)
                            diagnostic("Descoberta UDP: primeiro ciclo concluído; envios bem-sucedidos=" + sent + ", falhas=" + failed + ", destinos=" + string.Join(", ", destinations) + "." + (firstError == null ? "" : " Primeira falha: " + firstError));
                        else if (failed > 0 && diagnostic != null)
                            diagnostic("Descoberta UDP: " + failed + " falha(s) no envio. Primeira falha: " + firstError);
                        firstCycle = false;
                        try { await Task.Delay(IntervalMilliseconds, token).ConfigureAwait(false); }
                        catch (OperationCanceledException) { break; }
                    }
                }
                catch (Exception ex)
                {
                    if (diagnostic != null) diagnostic("ERRO na descoberta UDP do Master: " + ex.GetType().Name + " — " + ex.Message);
                }
                finally
                {
                    if (udp != null) try { udp.Close(); udp.Dispose(); } catch { }
                }
                if (!token.IsCancellationRequested)
                {
                    try { await Task.Delay(3000, token).ConfigureAwait(false); }
                    catch (OperationCanceledException) { break; }
                }
            }
        }

        public static async Task ListenLoopAsync(string clientKey, Action<string> onMasterFound, CancellationToken token, Action<string> diagnostic)
        {
            Action<string> report = message => { try { if (diagnostic != null) diagnostic(message); } catch { } };
            int receivedCount = 0;
            int rejectedCount = 0;
            // Se a porta estiver temporariamente ocupada ou a inicialização do socket
            // falhar, tenta novamente em vez de encerrar silenciosamente a descoberta.
            while (!token.IsCancellationRequested)
            {
                UdpClient udp = null;
                try
                {
                    udp = new UdpClient(AddressFamily.InterNetwork);
                    udp.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                    udp.Client.Bind(new IPEndPoint(IPAddress.Any, Port));
                    report("Descoberta Cliente: socket UDP aberto em 0.0.0.0:" + Port + "; aguardando anúncios do Master.");
                    using (token.Register(() => { try { udp.Close(); } catch { } }))
                    {
                        while (!token.IsCancellationRequested)
                        {
                            UdpReceiveResult received;
                            try { received = await udp.ReceiveAsync().ConfigureAwait(false); }
                            catch (ObjectDisposedException) { break; }
                            catch (SocketException) { if (token.IsCancellationRequested) break; throw; }
                            receivedCount++;
                            string remote = received.RemoteEndPoint == null ? "origem desconhecida" : received.RemoteEndPoint.ToString();
                            string payload;
                            try { payload = Encoding.UTF8.GetString(received.Buffer); }
                            catch (Exception ex) { report("Descoberta Cliente: falha ao decodificar pacote de " + remote + " (" + ex.GetType().Name + ")."); continue; }
                            string reason;
                            bool valid = TryValidateAnnouncement(payload, clientKey, out reason);
                            if (!valid)
                            {
                                rejectedCount++;
                                // Limita o volume do log: registra os primeiros 5 pacotes e depois 1 a cada 12.
                                if (rejectedCount <= 5 || rejectedCount % 12 == 0)
                                    report("Descoberta Cliente: pacote UDP recebido de " + remote + " (" + received.Buffer.Length + " bytes), mas rejeitado: " + reason + ". Total recebidos=" + receivedCount + ", rejeitados=" + rejectedCount + ".");
                                continue;
                            }
                            if (received.RemoteEndPoint == null || received.RemoteEndPoint.Address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(received.RemoteEndPoint.Address))
                            {
                                report("Descoberta Cliente: anúncio autenticado, mas origem ignorada por não ser IPv4 válido.");
                                continue;
                            }
                            string masterAddress = received.RemoteEndPoint.Address.ToString();
                            report("Descoberta Cliente: anúncio autenticado com sucesso. Master encontrado em " + masterAddress + ".");
                            try
                            {
                                if (onMasterFound != null) onMasterFound(masterAddress);
                                report("Descoberta Cliente: callback de atualização do endereço do Master executado para " + masterAddress + ".");
                            }
                            catch (Exception ex)
                            {
                                report("Descoberta Cliente: falha ao salvar/atualizar endereço do Master (" + ex.GetType().Name + "): " + ex.Message);
                            }
                        }
                    }
                }
                catch (Exception ex)
                {
                    if (token.IsCancellationRequested) break;
                    report("ERRO na descoberta UDP do Cliente (" + ex.GetType().Name + "): " + ex.Message + ". Nova tentativa em 3 segundos.");
                }
                finally { if (udp != null) try { udp.Close(); udp.Dispose(); } catch { } }
                try { await Task.Delay(3000, token).ConfigureAwait(false); }
                catch (OperationCanceledException) { break; }
            }
        }

    }
}
