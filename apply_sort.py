from pathlib import Path
p=Path('/mnt/data/lab1111/Master/Program.cs')
s=p.read_text(encoding='utf-8-sig')
# field definitions
old='''        bool checking, listMode=true, mapMode=false, searchHint=true, renderingCards=false;'''
new='''        bool checking, listMode=true, mapMode=false, searchHint=true, renderingCards=false;
        // Ordenação manual: preserva a seleção por IP e funciona com o DataGridView não vinculado.
        string sortColumn="state", sortSettingsPath;
        bool sortAscending=false; // Ordem inicial: computadores online primeiro.'''
assert old in s
s=s.replace(old,new,1)
old='''            lastSitePath=Path.Combine(configDir,"last-site.txt");
            LoadBrowserSettings(); LoadSchoolMap(); BuildInterface();'''
new='''            lastSitePath=Path.Combine(configDir,"last-site.txt");
            sortSettingsPath=Path.Combine(configDir,"list-sort.txt");
            LoadSortSettings();
            LoadBrowserSettings(); LoadSchoolMap(); BuildInterface();'''
assert old in s
s=s.replace(old,new,1)
# Sortmode on columns
for name in ['name','state','address','team','user']:
    old='Name="'+name+'"'
    idx=s.index(old,s.index('        void BuildGrid()'))
    old2='SortMode=DataGridViewColumnSortMode.NotSortable'
    start=s.index(old2,idx)
    s=s[:start]+s[start:].replace(old2,'SortMode=DataGridViewColumnSortMode.Programmatic',1)
# header click event
old='''            grid.CellPainting+=PaintGridCell;
            grid.CellClick+=(s,e)=>{
                if(e.RowIndex==-1&&e.ColumnIndex==grid.Columns["mark"].Index){SelectAllVisible();return;}
                if(e.RowIndex<0||e.ColumnIndex<0||e.RowIndex>=grid.Rows.Count)return;'''
new='''            UpdateSortGlyph();
            grid.CellPainting+=PaintGridCell;
            grid.ColumnHeaderMouseClick+=(s,e)=>
            {
                if(e.ColumnIndex<0)return;
                string column=grid.Columns[e.ColumnIndex].Name;
                if(column=="mark")SelectAllVisible();
                else if(IsSortableColumn(column))SortByColumn(column);
            };
            grid.CellClick+=(s,e)=>{
                if(e.RowIndex<0||e.ColumnIndex<0||e.RowIndex>=grid.Rows.Count)return;'''
assert old in s
s=s.replace(old,new,1)
# methods
old='''        IEnumerable<PcInfo> VisiblePcs()
        {
            var f=filter.SelectedItem as string??"Todos";
            var term=searchHint?"":search.Text.Trim();
            return devices.Values.Where(x=>(f=="Todos"||x.Group==f)&&
                (term.Length==0||x.DisplayName.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||
                 (x.Name??"").IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||
                 (x.UserName??"").IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||x.IP.Contains(term)))
                .OrderByDescending(x=>x.Online).ThenBy(x=>x.DisplayName).ToArray();
        }
'''
new='''        static bool IsSortableColumn(string column)
        {
            return column=="name"||column=="state"||column=="address"||
                column=="team"||column=="user";
        }
        void LoadSortSettings()
        {
            try
            {
                if(!File.Exists(sortSettingsPath))return;
                var options=File.ReadAllText(sortSettingsPath).Trim().Split('|');
                if(options.Length==2&&IsSortableColumn(options[0])&&
                    (options[1]=="asc"||options[1]=="desc"))
                {
                    sortColumn=options[0];sortAscending=options[1]=="asc";
                }
            }
            catch { /* Preferências antigas/corrompidas não devem impedir a abertura. */ }
        }
        void SaveSortSettings()
        {
            try { File.WriteAllText(sortSettingsPath,sortColumn+"|"+(sortAscending?"asc":"desc")); }
            catch { /* Falha de gravação não interfere nos comandos ou na ordenação atual. */ }
        }
        void SortByColumn(string column)
        {
            if(!IsSortableColumn(column))return;
            if(sortColumn==column)sortAscending=!sortAscending;
            else
            {
                sortColumn=column;
                sortAscending=column!="state"; // Ao escolher Status, online primeiro.
            }
            SaveSortSettings();
            UpdateSortGlyph();
            Render();
        }
        void UpdateSortGlyph()
        {
            foreach(DataGridViewColumn column in grid.Columns)
            {
                if(column.SortMode!=DataGridViewColumnSortMode.Programmatic)continue;
                column.HeaderCell.SortGlyphDirection=column.Name==sortColumn
                    ?(sortAscending?SortOrder.Ascending:SortOrder.Descending):SortOrder.None;
                column.HeaderCell.ToolTipText="Clique para ordenar; clique novamente para inverter";
            }
        }
        static int CompareIp(string first,string second)
        {
            IPAddress a,b;
            if(IPAddress.TryParse(first??"",out a)&&IPAddress.TryParse(second??"",out b))
            {
                byte[] aa=a.GetAddressBytes(), bb=b.GetAddressBytes();
                // Endereços IPv4 e IPv6 nunca são tratados como texto alfabético.
                int length=aa.Length.CompareTo(bb.Length);
                if(length!=0)return length;
                for(int i=0;i<aa.Length;i++)
                {
                    int comparison=aa[i].CompareTo(bb[i]);
                    if(comparison!=0)return comparison;
                }
                return 0;
            }
            return StringComparer.OrdinalIgnoreCase.Compare(first??"",second??"");
        }
        // Ordenação natural: PC2 vem antes de PC10, com ou sem zeros à esquerda.
        static int CompareNatural(string first,string second)
        {
            first=first??"";second=second??"";
            int a=0,b=0;
            while(a<first.Length&&b<second.Length)
            {
                if(char.IsDigit(first[a])&&char.IsDigit(second[b]))
                {
                    int startA=a,startB=b;
                    while(a<first.Length&&char.IsDigit(first[a]))a++;
                    while(b<second.Length&&char.IsDigit(second[b]))b++;
                    int meaningfulA=startA,meaningfulB=startB;
                    while(meaningfulA<a&&first[meaningfulA]=='0')meaningfulA++;
                    while(meaningfulB<b&&second[meaningfulB]=='0')meaningfulB++;
                    int numberLengthA=a-meaningfulA,numberLengthB=b-meaningfulB;
                    int size=numberLengthA.CompareTo(numberLengthB);
                    if(size!=0)return size;
                    for(int i=0;i<numberLengthA;i++)
                    {
                        int c=first[meaningfulA+i].CompareTo(second[meaningfulB+i]);
                        if(c!=0)return c;
                    }
                    // Em números iguais, usar menos zeros à esquerda como desempate.
                    int length=(a-startA).CompareTo(b-startB);
                    if(length!=0)return length;
                }
                else
                {
                    int c=char.ToUpperInvariant(first[a]).CompareTo(char.ToUpperInvariant(second[b]));
                    if(c!=0)return c;
                    a++;b++;
                }
            }
            return (first.Length-a).CompareTo(second.Length-b);
        }
        int CompareVisiblePcs(PcInfo left,PcInfo right)
        {
            int comparison=0;
            switch(sortColumn)
            {
                case "name": comparison=CompareNatural(left.DisplayName,right.DisplayName);break;
                case "state": comparison=left.Online.CompareTo(right.Online);break;
                case "address": comparison=CompareIp(left.IP,right.IP);break;
                case "team": comparison=StringComparer.CurrentCultureIgnoreCase.Compare(left.Group??"",right.Group??"");break;
                case "user":
                    string userA=left.Online?left.UserName:"",userB=right.Online?right.UserName:"";
                    bool missingA=string.IsNullOrWhiteSpace(userA),missingB=string.IsNullOrWhiteSpace(userB);
                    // Usuários indisponíveis sempre ficam por último, nas duas direções.
                    if(missingA!=missingB)return missingA?1:-1;
                    comparison=StringComparer.CurrentCultureIgnoreCase.Compare(userA??"",userB??"");break;
            }
            if(comparison!=0)return sortAscending?comparison:-comparison;
            // Desempate estável para as atualizações a cada 30 segundos.
            comparison=CompareNatural(left.DisplayName,right.DisplayName);
            return comparison!=0?comparison:CompareIp(left.IP,right.IP);
        }
        IEnumerable<PcInfo> VisiblePcs()
        {
            var f=filter.SelectedItem as string??"Todos";
            var term=searchHint?"":search.Text.Trim();
            var visible=devices.Values.Where(x=>(f=="Todos"||x.Group==f)&&
                (term.Length==0||x.DisplayName.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||
                 (x.Name??"").IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||
                 (x.UserName??"").IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0||x.IP.Contains(term)))
                .ToArray();
            Array.Sort(visible,CompareVisiblePcs);
            return visible;
        }
'''
assert old in s
s=s.replace(old,new,1)
s=s.replace('Text="LabComandos Master v1.11.0"','Text="LabComandos Master v1.11.1"',1)
s=s.replace('Text="Master v1.11.0 — Mapa 2D','Text="Master v1.11.1 — Mapa 2D',1)
p.write_text(s,encoding='utf-8-sig')
print('Applied sorting patch:', p)
