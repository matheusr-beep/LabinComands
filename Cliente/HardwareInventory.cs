using System;
using System.Collections.Generic;
using System.Globalization;
using System.Management;
using System.Text;
using LabComandos;

namespace LabCliente
{
    // Consulta somente leitura. Funciona no Windows 7/10 com o Cliente iniciado
    // na sessão de usuário normal, desde que o serviço WMI esteja disponível.
    partial class ClientContext
    {
        static List<Dictionary<string,string>> WmiRows(string query,params string[] columns)
        {
            var output=new List<Dictionary<string,string>>();
            using(var search=new ManagementObjectSearcher(query))
            using(var results=search.Get())
            {
                foreach(ManagementBaseObject item in results)
                {
                    var row=new Dictionary<string,string>();
                    foreach(var column in columns)
                    {
                        var value=item[column];
                        row[column]=value==null?"":Convert.ToString(value,CultureInfo.InvariantCulture);
                    }
                    output.Add(row);
                }
            }
            return output;
        }
        static string HardwareField(Dictionary<string,string> row,string key)
        {
            string v;return row.TryGetValue(key,out v)&&!string.IsNullOrWhiteSpace(v)?v.Trim():"Não informado";
        }
        Response HardwareInventory()
        {
            var result=new StringBuilder();
            result.AppendLine("Computador: "+Environment.MachineName);
            string sessionUser=CurrentSessionUserName();
            result.AppendLine("Usuário: "+(string.IsNullOrWhiteSpace(sessionUser)?"Não disponível":sessionUser));
            result.AppendLine();
            try
            {
                var os=WmiRows("SELECT Caption,OSArchitecture FROM Win32_OperatingSystem","Caption","OSArchitecture");
                if(os.Count>0)result.AppendLine("Sistema: "+HardwareField(os[0],"Caption")+" ("+HardwareField(os[0],"OSArchitecture")+")");
            }
            catch(Exception ex){result.AppendLine("Sistema: não disponível ("+ex.Message+")");}
            result.AppendLine();
            result.AppendLine("PROCESSADOR");
            try
            {
                var processors=WmiRows("SELECT Name,NumberOfCores,NumberOfLogicalProcessors FROM Win32_Processor",
                    "Name","NumberOfCores","NumberOfLogicalProcessors");
                foreach(var cpu in processors)
                    result.AppendLine(HardwareField(cpu,"Name")+" — "+HardwareField(cpu,"NumberOfCores")+
                        " núcleos / "+HardwareField(cpu,"NumberOfLogicalProcessors")+" threads");
                if(processors.Count==0)result.AppendLine("Não encontrado");
            }
            catch(Exception ex){result.AppendLine("Não disponível: "+ex.Message);}
            result.AppendLine();
            result.AppendLine("PLACA-MÃE");
            try
            {
                var boards=WmiRows("SELECT Manufacturer,Product FROM Win32_BaseBoard","Manufacturer","Product");
                foreach(var board in boards)
                    result.AppendLine(HardwareField(board,"Manufacturer")+" — "+HardwareField(board,"Product"));
                if(boards.Count==0)result.AppendLine("Não encontrada");
            }
            catch(Exception ex){result.AppendLine("Não disponível: "+ex.Message);}
            result.AppendLine();
            result.AppendLine("MEMÓRIA RAM");
            try
            {
                var banks=WmiRows("SELECT Capacity,Speed,Manufacturer FROM Win32_PhysicalMemory",
                    "Capacity","Speed","Manufacturer");
                ulong total=0;int index=0;
                foreach(var bank in banks)
                {
                    ulong capacity;
                    ulong.TryParse(HardwareField(bank,"Capacity"),NumberStyles.Integer,CultureInfo.InvariantCulture,out capacity);
                    total+=capacity;index++;
                    result.AppendLine("Módulo "+index+": "+(capacity/(1024.0*1024*1024)).ToString("0.##",CultureInfo.InvariantCulture)+
                        " GB — "+HardwareField(bank,"Speed")+" MHz — "+HardwareField(bank,"Manufacturer"));
                }
                result.AppendLine("Total instalado: "+(total/(1024.0*1024*1024)).ToString("0.##",CultureInfo.InvariantCulture)+" GB");
            }
            catch(Exception ex){result.AppendLine("Não disponível: "+ex.Message);}
            result.AppendLine();
            result.AppendLine("ARMAZENAMENTO (DISCOS FÍSICOS)");
            try
            {
                var disks=WmiRows("SELECT Model,Size,InterfaceType FROM Win32_DiskDrive",
                    "Model","Size","InterfaceType");
                foreach(var disk in disks)
                {
                    ulong size;
                    ulong.TryParse(HardwareField(disk,"Size"),NumberStyles.Integer,CultureInfo.InvariantCulture,out size);
                    result.AppendLine(HardwareField(disk,"Model")+" — "+(size/(1000.0*1000*1000)).ToString("0.#",CultureInfo.InvariantCulture)+
                        " GB — "+HardwareField(disk,"InterfaceType"));
                }
                if(disks.Count==0)result.AppendLine("Nenhum disco informado");
            }
            catch(Exception ex){result.AppendLine("Não disponível: "+ex.Message);}
            return Good(result.ToString());
        }
    }
}
