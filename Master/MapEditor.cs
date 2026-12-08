using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Windows.Forms;
using LabComandos;

namespace LabMaster
{
    // Persistência independente: o cadastro de computadores continua em master-pcs.txt.
    // As posições são relativas a uma área lógica fixa, não aos pixels da janela.
    public sealed class SchoolMapData
    {
        public int CurrentFloorId { get; set; }
        public int NextRoomId { get; set; }
        public List<MapFloorData> Floors { get; set; }
        public List<MapPcData> Computers { get; set; }
        public List<MapObjectData> Objects { get; set; }
        public Dictionary<string, string> HardwareCache { get; set; }
        // Configurações do editor; nullable permite abrir mapas antigos sem estes campos.
        public bool? SnapToGrid { get; set; }
        public bool? ShowGrid { get; set; }
        public int GridSpacing { get; set; }
        public SchoolMapData()
        {
            Floors=new List<MapFloorData>();Computers=new List<MapPcData>();Objects=new List<MapObjectData>();
            HardwareCache=new Dictionary<string,string>();NextRoomId=1;
            SnapToGrid=true;ShowGrid=true;GridSpacing=20;
        }
    }
    public sealed class MapFloorData
    {
        public int Id { get; set; }
        public int Level { get; set; }
        public string Name { get; set; }
        // Dimensões lógicas independentes para cada andar (compatíveis com plantas antigas).
        public float Width { get; set; }
        public float Height { get; set; }
        public List<MapRoomData> Rooms { get; set; }
        public MapFloorData(){Rooms=new List<MapRoomData>();Width=1000f;Height=620f;}
    }
    public sealed class MapRoomData
    {
        public int Id { get; set; }
        public string Name { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Width { get; set; }
        public float Height { get; set; }
    }
    // Objetos físicos são independentes dos PCs e das salas para preservar mapas antigos.
    public sealed class MapObjectData
    {
        public int Id { get; set; }
        public int FloorId { get; set; }
        public string Kind { get; set; }
        public string Name { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        public float Width { get; set; }
        public float Height { get; set; }
        public string Color { get; set; }
    }
    public sealed class MapPcData
    {
        public string IP { get; set; }
        public string ClientId { get; set; }
        public int FloorId { get; set; }
        public float X { get; set; }
        public float Y { get; set; }
        // pc (padrão), user ou ip. Nulo em mapas antigos = nome do PC.
        public string LabelMode { get; set; }
    }
    internal sealed class MapDrawingPanel : Panel
    {
        internal MapDrawingPanel()
        {
            BackColor=Palette.Background;TabStop=true;
            SetStyle(ControlStyles.UserPaint|ControlStyles.AllPaintingInWmPaint|
                ControlStyles.OptimizedDoubleBuffer|ControlStyles.ResizeRedraw|ControlStyles.Selectable,true);
        }
    }
    public partial class MainForm
    {
        const float MapDefaultWidth=1000f, MapDefaultHeight=620f;
        const float MapMinWidth=400f, MapMinHeight=260f;
        const float MapMaxWidth=5000f, MapMaxHeight=3500f;
        float MapWorldWidth{get{return CurrentMapFloor==null?MapDefaultWidth:CurrentMapFloor.Width;}}
        float MapWorldHeight{get{return CurrentMapFloor==null?MapDefaultHeight:CurrentMapFloor.Height;}}
        SchoolMapData mapData;
        string mapPath;
        Panel mapEditor;
        MapDrawingPanel mapSurface;
        Label mapHint, mapSelectionInfo, mapPcInfo;
        ComboBox mapLabelModeSelector;
        bool mapLabelModeSyncing;
        string mapPendingLabelMode="pc";
        ToolStripLabel floorHeading, mapFloorDimensions;
        Button mapMoveButton, mapRemoveButton, mapHardwareButton;
        ToolStripButton mapFloorDown, mapFloorUp;
        int mapSelectedRoomId=-1;
        int mapSelectedObjectId=-1, mapNextObjectId=1;
        string mapPendingObjectKind;
        PointF mapObjectOriginal;
        string mapFocusedIp, mapPendingIp;
        float mapZoom=1f, mapPanX, mapPanY;
        enum MapAction { None, Selection, DragRoom, ResizeRoom, ResizeFloor, DragGroup, DragObject, Pan }
        MapAction mapAction=MapAction.None;
        PointF mapPointerStart;
        Point mapScreenStart;
        RectangleF mapSelectionRect;
        bool mapSelectionAdditive;
        int mapResizeMask;
        RectangleF mapRoomOriginal;
        SizeF mapFloorOriginal;
        float mapFloorResizeStartScale;
        PointF mapFloorResizeStartOrigin;
        int mapFloorResizeMask;
        Dictionary<int,RectangleF> mapInitialFloorRooms=new Dictionary<int,RectangleF>();
        Dictionary<string,PointF> mapInitialFloorPcs=new Dictionary<string,PointF>();
        Dictionary<string,PointF> mapInitialPcPositions=new Dictionary<string,PointF>();
        bool mapMovingOne;
        bool mapChanged;
        // Edição explícita: por padrão o mapa é somente leitura.
        bool mapEditEnabled=false;
        readonly List<Button> mapMutationButtons=new List<Button>();
        readonly List<ToolStripItem> mapMutationItems=new List<ToolStripItem>();
        readonly Stack<string> mapUndoHistory=new Stack<string>();
        const int MapUndoLimit=40;
        ToolStripButton mapEditToggleButton,mapUndoButton,mapFullscreenButton;
        bool mapSpaceHeld;
        ToolStripDropDownButton mapGridMenu;
        ToolStripMenuItem mapSnapItem,mapShowGridItem;
        readonly Dictionary<int,ToolStripMenuItem> mapGridSpacingItems=new Dictionary<int,ToolStripMenuItem>();
        string mapDragAnchorIp;
        string mapGestureSnapshot;
        string mapTooltipIp;
        readonly List<MapPcLabel> mapDisplayedLabels=new List<MapPcLabel>();

        // Pré-visualização da tela ao manter o ponteiro sobre um PC no mapa.
        System.Windows.Forms.Timer mapScreenPreviewTimer;
        Form mapScreenPreviewForm;
        PictureBox mapScreenPreviewPicture;
        Label mapScreenPreviewCaption;
        string mapScreenPreviewIp;
        Point mapScreenPreviewCursor;
        bool mapScreenPreviewBusy;

        sealed class MapPcLabel
        {
            public string IP,Name,ClientId;
            public PointF Anchor;
            public Rectangle Bounds;
            public bool Selected;
        }

        PcInfo ResolveMapPc(MapPcData place)
        {
            if(place==null)return null;
            if(!string.IsNullOrWhiteSpace(place.ClientId))
            {
                var byId=devices.Values.FirstOrDefault(pc=>string.Equals(pc.ClientId,place.ClientId,StringComparison.OrdinalIgnoreCase));
                if(byId!=null)return byId;
            }
            PcInfo byIp;return devices.TryGetValue(place.IP??"",out byIp)?byIp:null;
        }
        MapFloorData CurrentMapFloor
        {
            get
            {
                if(mapData==null)return null;
                return mapData.Floors.FirstOrDefault(f=>f.Id==mapData.CurrentFloorId);
            }
        }
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
        {
            if(mapMode&&mapFullscreen&&keyData==Keys.Escape)
            {ToggleMapFullscreen();return true;}
            if(mapMode&&mapEditEnabled&&mapSurface!=null&&mapSurface.Focused&&
                keyData==(Keys.Control|Keys.Z))
            {UndoMapEdit();return true;}
            return base.ProcessCmdKey(ref msg,keyData);
        }
        // Capturas em memória permitem desfazer várias edições mesmo após o salvamento automático.
        string CaptureMapState(){return Protocol.Json.Serialize(mapData);}
        void CommitMapEdit(string before)
        {
            if(string.IsNullOrEmpty(before)||before==CaptureMapState())return;
            if(mapUndoHistory.Count>=MapUndoLimit)
            {
                var previous=mapUndoHistory.Reverse().Skip(1).ToArray();
                mapUndoHistory.Clear();
                foreach(var snapshot in previous)mapUndoHistory.Push(snapshot);
            }
            mapUndoHistory.Push(before);
            UpdateMapEditUi();
        }
        void UndoMapEdit()
        {
            if(!mapEditEnabled||mapUndoHistory.Count==0)return;
            var cached=mapData.HardwareCache;
            var previous=Protocol.Json.Deserialize<SchoolMapData>(mapUndoHistory.Pop());
            if(previous==null)return;
            // Inventário de hardware não faz parte das operações de edição da planta.
            previous.HardwareCache=cached;
            mapData=previous;
            selectedIps.Clear();
            ResetMapInteraction();
            SaveSchoolMap();UpdateMapUi();UpdateMapEditUi();RenderSelection();
            if(mapHint!=null)mapHint.Text="Última alteração desfeita. Você pode continuar editando a planta.";
        }
        Button MapMutationButton(string caption,EventHandler click,int width)
        {
            var button=MapActionButton(caption,click,width);
            mapMutationButtons.Add(button);
            return button;
        }
        void ToggleMapEditMode()
        {
            mapEditEnabled=!mapEditEnabled;
            if(!mapEditEnabled)ResetMapInteraction();
            UpdateMapEditUi();UpdateMapDetails();
            if(mapSurface!=null){mapSurface.Cursor=Cursors.Default;mapSurface.Invalidate();}
        }
        void UpdateMapEditUi()
        {
            foreach(var button in mapMutationButtons)if(button!=null&&!button.IsDisposed)button.Enabled=mapEditEnabled;
            foreach(var item in mapMutationItems)if(item!=null&&!item.IsDisposed)item.Enabled=mapEditEnabled;
            if(mapEditToggleButton!=null)
            {
                mapEditToggleButton.Text=mapEditEnabled?"Concluir edição":"Habilitar edição";
                mapEditToggleButton.Checked=mapEditEnabled;
                mapEditToggleButton.BackColor=mapEditEnabled?Palette.AccentSoft:Palette.Raised;
                mapEditToggleButton.ForeColor=Palette.Text;
            }
            if(mapUndoButton!=null)
            {
                mapUndoButton.Enabled=mapEditEnabled&&mapUndoHistory.Count>0;
                mapUndoButton.Text="Desfazer"+(mapUndoHistory.Count>0?" ("+mapUndoHistory.Count+")":"");
            }
            if(mapHint!=null&&mapAction==MapAction.None&&string.IsNullOrEmpty(mapPendingIp))
                mapHint.Text=mapEditEnabled?
                    "EDIÇÃO ATIVA • Grade: menu superior (Alt ignora encaixe) • Shift: selecionar área • Ctrl+Z: desfazer":
                    "VISUALIZAÇÃO • Selecione PCs para consultar informações • Zoom pela rodinha • Habilite edição para modificar a planta";
            if(mapLabelModeSelector!=null)
                mapLabelModeSelector.Enabled=mapEditEnabled&&mapFocusedIp!=null&&
                    mapData!=null&&mapData.Computers.Any(p=>p.IP==mapFocusedIp&&p.FloorId==mapData.CurrentFloorId);
            if(mapSurface!=null)mapSurface.Invalidate();
        }
        void HideMapScreenPreview()
        {
            if(mapScreenPreviewTimer!=null)mapScreenPreviewTimer.Stop();
            mapScreenPreviewIp=null;
            if(mapScreenPreviewForm!=null&&!mapScreenPreviewForm.IsDisposed)mapScreenPreviewForm.Hide();
        }

        void UpdateMapScreenPreview(MouseEventArgs e)
        {
            var place=MapPcAt(ScreenToMap(e.Location))??MapPcAtLabel(e.Location);
            var pc=ResolveMapPc(place);
            mapScreenPreviewCursor=mapSurface.PointToScreen(e.Location);
            if(pc==null||!pc.Online||string.IsNullOrWhiteSpace(key.Text)||key.Text.Trim().Length<20)
            {HideMapScreenPreview();return;}
            if(mapScreenPreviewIp==pc.IP)
            {
                if(mapScreenPreviewForm!=null&&mapScreenPreviewForm.Visible)
                    PositionMapScreenPreview(mapScreenPreviewCursor);
                return;
            }
            HideMapScreenPreview();
            mapScreenPreviewIp=pc.IP;
            if(mapScreenPreviewTimer==null)
            {
                mapScreenPreviewTimer=new System.Windows.Forms.Timer();
                mapScreenPreviewTimer.Interval=1200;
                mapScreenPreviewTimer.Tick+=async(s,args)=>await RefreshMapScreenPreview();
            }
            mapScreenPreviewTimer.Interval=1200;
            mapScreenPreviewTimer.Start();
        }

        void PositionMapScreenPreview(Point cursor)
        {
            if(mapScreenPreviewForm==null||mapScreenPreviewForm.IsDisposed)return;
            var area=Screen.FromPoint(cursor).WorkingArea;
            int x=cursor.X+22,y=cursor.Y+22;
            if(x+mapScreenPreviewForm.Width>area.Right)x=cursor.X-mapScreenPreviewForm.Width-18;
            if(y+mapScreenPreviewForm.Height>area.Bottom)y=cursor.Y-mapScreenPreviewForm.Height-18;
            mapScreenPreviewForm.Location=new Point(Math.Max(area.Left,Math.Min(area.Right-mapScreenPreviewForm.Width,x)),
                Math.Max(area.Top,Math.Min(area.Bottom-mapScreenPreviewForm.Height,y)));
        }

        async Task RefreshMapScreenPreview()
        {
            if(mapScreenPreviewBusy||string.IsNullOrWhiteSpace(mapScreenPreviewIp)||mapSurface==null||mapSurface.IsDisposed)return;
            string ip=mapScreenPreviewIp,secret=key.Text.Trim();
            if(secret.Length<20){HideMapScreenPreview();return;}
            PcInfo pc; if(!devices.TryGetValue(ip,out pc)||pc==null||!pc.Online){HideMapScreenPreview();return;}
            mapScreenPreviewBusy=true;
            try
            {
                var response=await Task.Run(()=>SendScreenWithLogonFallback(ip,secret));
                if(mapScreenPreviewIp!=ip||mapSurface==null||mapSurface.IsDisposed)return;
                EnsureMapScreenPreview();
                if(response!=null&&response.Ok&&!string.IsNullOrEmpty(response.ScreenImageBase64))
                {
                    byte[] bytes=Convert.FromBase64String(response.ScreenImageBase64);
                    using(var stream=new MemoryStream(bytes))using(var image=Image.FromStream(stream))
                    {
                        var copy=new Bitmap(image);var old=mapScreenPreviewPicture.Image;
                        mapScreenPreviewPicture.Image=copy;if(old!=null)old.Dispose();
                    }
                    mapScreenPreviewCaption.Text=pc.DisplayName+"  •  "+ip+"  •  AO VIVO";
                }
                else mapScreenPreviewCaption.Text=pc.DisplayName+"  •  Tela indisponível";
                PositionMapScreenPreview(mapScreenPreviewCursor);
                if(!mapScreenPreviewForm.Visible)mapScreenPreviewForm.Show(this);
                mapScreenPreviewForm.BringToFront();
                if(mapScreenPreviewTimer!=null)mapScreenPreviewTimer.Interval=2500;
            }
            catch(Exception ex)
            {
                if(mapScreenPreviewIp==ip)
                {
                    EnsureMapScreenPreview();mapScreenPreviewCaption.Text="Prévia indisponível: "+ex.Message;
                    PositionMapScreenPreview(mapScreenPreviewCursor);
                    if(!mapScreenPreviewForm.Visible)mapScreenPreviewForm.Show(this);
                    if(mapScreenPreviewTimer!=null)mapScreenPreviewTimer.Interval=4000;
                }
            }
            finally{mapScreenPreviewBusy=false;}
        }

        void EnsureMapScreenPreview()
        {
            if(mapScreenPreviewForm!=null&&!mapScreenPreviewForm.IsDisposed)return;
            mapScreenPreviewPicture=new PictureBox{Dock=DockStyle.Fill,BackColor=Color.Black,SizeMode=PictureBoxSizeMode.Zoom};
            mapScreenPreviewCaption=new Label{Dock=DockStyle.Bottom,Height=27,Padding=new Padding(8,5,4,3),
                BackColor=Color.FromArgb(35,39,46),ForeColor=Color.White,Font=new Font("Segoe UI",8.5f),AutoEllipsis=true};
            var body=new Panel{Dock=DockStyle.Fill,Padding=new Padding(1),BackColor=Color.FromArgb(35,39,46)};
            body.Controls.Add(mapScreenPreviewPicture);body.Controls.Add(mapScreenPreviewCaption);
            mapScreenPreviewForm=new Form{Text="Prévia do computador",FormBorderStyle=FormBorderStyle.FixedToolWindow,
                StartPosition=FormStartPosition.Manual,ShowInTaskbar=false,TopMost=false,Size=new Size(440,285),
                MinimizeBox=false,MaximizeBox=false};
            mapScreenPreviewForm.Controls.Add(body);
            mapScreenPreviewForm.FormClosed+=(s,e)=>{if(mapScreenPreviewPicture!=null&&mapScreenPreviewPicture.Image!=null){mapScreenPreviewPicture.Image.Dispose();mapScreenPreviewPicture.Image=null;}mapScreenPreviewForm=null;};
        }

        void UpdateMapPcTooltip(MouseEventArgs e)
        {
            var item=MapPcAt(ScreenToMap(e.Location))??MapPcAtLabel(e.Location);
            string address=item==null?null:item.IP;
            if(mapTooltipIp==address)return;
            mapTooltipIp=address;
            PcInfo pc;
            var mapped=MapPcAt(ScreenToMap(e.Location))??MapPcAtLabel(e.Location);
            pc=ResolveMapPc(mapped);
            hints.SetToolTip(mapSurface,pc!=null?pc.DisplayName+"  •  "+pc.IP+
                (pc.Online&&!string.IsNullOrWhiteSpace(pc.UserName)?"  •  Usuário: "+pc.UserName:""):string.Empty);
        }
        MapPcData MapPcAtLabel(Point location)
        {
            // Os rótulos deslocados continuam selecionáveis, como os próprios computadores.
            var label=mapDisplayedLabels.LastOrDefault(item=>item.Bounds.Contains(location));
            return label==null?null:mapData.Computers.FirstOrDefault(pc=>pc.FloorId==mapData.CurrentFloorId&&
                ((!string.IsNullOrWhiteSpace(label.ClientId)&&pc.ClientId==label.ClientId)||
                 (string.IsNullOrWhiteSpace(label.ClientId)&&pc.IP==label.IP)));
        }
        void LoadSchoolMap()
        {
            mapPath=Path.Combine(configDir,"school-map.json");
            mapData=null;
            try
            {
                if(File.Exists(mapPath))mapData=Protocol.Json.Deserialize<SchoolMapData>(File.ReadAllText(mapPath));
            }
            catch(Exception e)
            {
                UiMessage.Show("Não foi possível abrir a planta salva. O arquivo original foi preservado.\n\n"+e.Message,
                    "Mapa da escola",MessageBoxButtons.OK,MessageBoxIcon.Warning);
            }
            if(mapData==null)mapData=new SchoolMapData();
            if(mapData.Floors==null)mapData.Floors=new List<MapFloorData>();
            if(mapData.Computers==null)mapData.Computers=new List<MapPcData>();
            if(mapData.HardwareCache==null)mapData.HardwareCache=new Dictionary<string,string>();
            if(mapData.Objects==null)mapData.Objects=new List<MapObjectData>();
            mapNextObjectId=mapData.Objects.Count==0?1:mapData.Objects.Max(o=>o.Id)+1;
            if(!mapData.SnapToGrid.HasValue)mapData.SnapToGrid=true;
            if(!mapData.ShowGrid.HasValue)mapData.ShowGrid=true;
            if(!new[]{10,20,40,80}.Contains(mapData.GridSpacing))mapData.GridSpacing=20;
            if(mapData.Floors.Count==0)
            {
                mapData.Floors.Add(new MapFloorData{Id=0,Level=0,Name="Andar 0"});
                mapData.CurrentFloorId=0;
            }
            foreach(var floor in mapData.Floors)
            {
                if(floor.Rooms==null)floor.Rooms=new List<MapRoomData>();
                // As versões anteriores não gravavam Width/Height.
                if(float.IsNaN(floor.Width)||float.IsInfinity(floor.Width)||floor.Width<=0)floor.Width=MapDefaultWidth;
                if(float.IsNaN(floor.Height)||float.IsInfinity(floor.Height)||floor.Height<=0)floor.Height=MapDefaultHeight;
                floor.Width=Clamp(floor.Width,MapMinWidth,MapMaxWidth);
                floor.Height=Clamp(floor.Height,MapMinHeight,MapMaxHeight);
            }
            if(!mapData.Floors.Any(f=>f.Id==mapData.CurrentFloorId))
                mapData.CurrentFloorId=mapData.Floors.OrderBy(f=>f.Level).First().Id;
            int roomMax=mapData.Floors.SelectMany(f=>f.Rooms).Select(r=>r.Id).DefaultIfEmpty(0).Max();
            mapData.NextRoomId=Math.Max(mapData.NextRoomId,roomMax+1);
        }
        void SaveSchoolMap()
        {
            if(mapData==null||string.IsNullOrWhiteSpace(mapPath))return;
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(mapPath));
                string next=mapPath+".tmp";
                File.WriteAllText(next,Protocol.Json.Serialize(mapData));
                // Substituição atômica com backup. Nunca exclui o mapa original antes
                // de a nova versão estar pronta.
                if(File.Exists(mapPath))File.Replace(next,mapPath,mapPath+".bak");
                else File.Move(next,mapPath);
            }
            catch(Exception e){Log("Falha ao salvar mapa: "+e.Message);}
        }
        void PrepareMapObject(string kind)
        {
            if(!mapEditEnabled)return;
            mapPendingObjectKind=kind;mapSelectedRoomId=-1;mapSelectedObjectId=-1;
            mapHint.Text="Clique na planta para posicionar: "+MapObjectName(kind)+". Esc cancela.";
            mapSurface.Cursor=Cursors.Cross;mapSurface.Focus();
        }
        string MapObjectName(string kind)
        {
            switch(kind){case "table":return "Mesa";case "chair":return "Cadeira";case "wall":return "Parede";case "door":return "Porta";case "window":return "Janela";case "board":return "Quadro";case "projector":return "Projetor";case "printer":return "Impressora";case "cabinet":return "Armário";case "text":return "Texto";default:return "Objeto";}
        }
        void RemoveMapObject()
        {
            if(!mapEditEnabled||mapSelectedObjectId<0)return;
            var obj=mapData.Objects.FirstOrDefault(o=>o.Id==mapSelectedObjectId&&o.FloorId==mapData.CurrentFloorId);
            if(obj==null)return;
            var before=CaptureMapState();mapData.Objects.Remove(obj);mapSelectedObjectId=-1;
            CommitMapEdit(before);SaveSchoolMap();mapSurface.Invalidate();
            mapHint.Text="Objeto removido da planta.";
        }
        // Amplia a representação visual dos objetos em relação aos ícones dos PCs.
        // O fator é aplicado somente na renderização: os dados salvos no JSON permanecem compatíveis.
        const float MapObjectVisualScale=1.5f;
        RectangleF MapObjectRect(MapObjectData obj)
        {
            var p=MapToScreen(new PointF(obj.X,obj.Y));float z=MapScale();
            float w=obj.Width*z*MapObjectVisualScale,h=obj.Height*z*MapObjectVisualScale;
            return new RectangleF(p.X-(w-obj.Width*z)/2f,p.Y-(h-obj.Height*z)/2f,w,h);
        }
        void DrawMapObjectSymbol(Graphics g, MapObjectData obj, RectangleF r, Color fill, Color edge)
        {
            float w=r.Width,h=r.Height;
            float unit=Math.Max(1f,Math.Min(w,h)/18f);
            using(var pen=new Pen(edge,Math.Max(1f,unit*1.25f)))
            using(var detail=new Pen(Color.FromArgb(225,edge),Math.Max(1f,unit)))
            using(var brush=new SolidBrush(fill))
            using(var dark=new SolidBrush(Color.FromArgb(75,0,0,0)))
            {
                pen.LineJoin=LineJoin.Round; detail.LineJoin=LineJoin.Round;
                RectangleF inner=RectangleF.Inflate(r,-unit*2,-unit*2);
                if(inner.Width<2||inner.Height<2)inner=r;
                float x=inner.X,y=inner.Y,cx=inner.X+inner.Width/2f,cy=inner.Y+inner.Height/2f;
                switch(obj.Kind)
                {
                    case "table":
                        g.FillRectangle(dark,inner.X+unit,inner.Y+unit*2,inner.Width,inner.Height-unit*2);
                        g.FillRectangle(brush,inner);g.DrawRectangle(pen,inner.X,inner.Y,inner.Width,inner.Height);
                        g.DrawLine(detail,x+unit*2,y+unit*2,x+unit*2,y+inner.Height-unit*2);
                        g.DrawLine(detail,x+inner.Width-unit*2,y+unit*2,x+inner.Width-unit*2,y+inner.Height-unit*2);
                        break;
                    case "chair":
                        g.FillRectangle(brush,x+unit*2,y+unit*2,inner.Width-unit*4,inner.Height*.28f);
                        g.DrawRectangle(pen,x+unit*2,y+unit*2,inner.Width-unit*4,inner.Height*.28f);
                        g.FillRectangle(brush,x+unit*2,y+inner.Height*.48f,inner.Width-unit*4,inner.Height*.32f);
                        g.DrawRectangle(pen,x+unit*2,y+inner.Height*.48f,inner.Width-unit*4,inner.Height*.32f);
                        g.DrawLine(pen,x+unit*3,y+inner.Height*.80f,x+unit*3,y+inner.Height-unit);
                        g.DrawLine(pen,x+inner.Width-unit*3,y+inner.Height*.80f,x+inner.Width-unit*3,y+inner.Height-unit);
                        break;
                    case "wall":
                        g.FillRectangle(brush,r);g.DrawRectangle(pen,r.X,r.Y,r.Width,r.Height);
                        if(w>h*1.4f){for(float xx=r.Left+unit*5;xx<r.Right;xx+=unit*8)g.DrawLine(detail,xx,r.Top,xx,r.Bottom);}
                        else {for(float yy=r.Top+unit*5;yy<r.Bottom;yy+=unit*8)g.DrawLine(detail,r.Left,yy,r.Right,yy);}
                        break;
                    case "door":
                        g.DrawLine(pen,x,y+inner.Height,x,y+unit*2);
                        g.DrawLine(pen,x,y+unit*2,x+inner.Width*.78f,y+unit*2);
                        g.DrawLine(detail,x,y+inner.Height,x+inner.Width*.78f,y+inner.Height);
                        if(inner.Width>inner.Height)g.DrawArc(pen,x,y+unit*2,inner.Width*.95f,inner.Height*1.7f,180,90);
                        else g.DrawArc(pen,x,y+unit*2,inner.Width*1.7f,inner.Height*.95f,270,90);
                        g.FillEllipse(brush,x+inner.Width*.68f,y+inner.Height*.42f,unit*2,unit*2);
                        break;
                    case "window":
                        g.FillRectangle(brush,inner);g.DrawRectangle(pen,inner.X,inner.Y,inner.Width,inner.Height);
                        g.DrawLine(pen,cx,inner.Top,cx,inner.Bottom);g.DrawLine(pen,inner.Left,cy,inner.Right,cy);
                        g.DrawLine(detail,inner.Left+unit,inner.Top+unit,inner.Right-unit,inner.Top+unit);
                        break;
                    case "board":
                        g.FillRectangle(dark,x+unit*2,y+unit*3,inner.Width,inner.Height*.72f);
                        g.FillRectangle(brush,x,y+unit,inner.Width,inner.Height*.72f);
                        g.DrawRectangle(pen,x,y+unit,inner.Width,inner.Height*.72f);
                        g.DrawLine(detail,x+unit*3,y+inner.Height*.25f,x+inner.Width*.55f,y+inner.Height*.25f);
                        g.DrawLine(detail,x+unit*3,y+inner.Height*.43f,x+inner.Width*.78f,y+inner.Height*.43f);
                        g.DrawLine(pen,cx,y+inner.Height*.74f,cx,y+inner.Height+unit*2);
                        g.DrawLine(pen,cx-unit*4,y+inner.Height+unit*2,cx+unit*4,y+inner.Height+unit*2);
                        break;
                    case "projector":
                        g.FillRectangle(brush,inner);g.DrawRectangle(pen,inner.X,inner.Y,inner.Width,inner.Height);
                        g.FillEllipse(dark,cx-inner.Width*.18f,cy-inner.Height*.23f,inner.Width*.36f,inner.Height*.46f);
                        g.DrawEllipse(pen,cx-inner.Width*.18f,cy-inner.Height*.23f,inner.Width*.36f,inner.Height*.46f);
                        g.DrawLine(detail,x+unit*2,y+unit*2,x+inner.Width-unit*2,y+unit*2);
                        break;
                    case "printer":
                        g.FillRectangle(brush,x+unit,y+inner.Height*.28f,inner.Width-unit*2,inner.Height*.58f);
                        g.DrawRectangle(pen,x+unit,y+inner.Height*.28f,inner.Width-unit*2,inner.Height*.58f);
                        g.FillRectangle(dark,x+inner.Width*.22f,y+unit,inner.Width*.56f,inner.Height*.36f);
                        g.DrawRectangle(pen,x+inner.Width*.22f,y+unit,inner.Width*.56f,inner.Height*.36f);
                        g.DrawLine(detail,x+unit*3,y+inner.Height*.62f,x+inner.Width-unit*3,y+inner.Height*.62f);
                        g.FillEllipse(brush,x+inner.Width*.72f,y+inner.Height*.43f,unit*2,unit*2);
                        break;
                    case "cabinet":
                        g.FillRectangle(brush,inner);g.DrawRectangle(pen,inner.X,inner.Y,inner.Width,inner.Height);
                        g.DrawLine(pen,cx,inner.Top,cx,inner.Bottom);
                        g.DrawLine(detail,inner.Left,inner.Top+inner.Height*.48f,inner.Right,inner.Top+inner.Height*.48f);
                        g.FillEllipse(dark,cx-unit*2,cy-unit,cx>0?unit*1.2f:unit,unit*2);
                        g.FillEllipse(dark,cx+unit,cy-unit,unit*1.2f,unit*2);
                        break;
                    case "text":
                        using(var font=new Font("Segoe UI",Math.Max(7f,Math.Min(13f,h*.42f)),FontStyle.Bold))
                            TextRenderer.DrawText(g,string.IsNullOrWhiteSpace(obj.Name)?"Texto":obj.Name,font,Rectangle.Round(r),Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
                        break;
                    default:
                        g.FillRectangle(brush,inner);g.DrawRectangle(pen,inner.X,inner.Y,inner.Width,inner.Height);break;
                }
            }
        }
        void DrawMapObjects(Graphics g)
        {
            if(mapData.Objects==null)return;
            foreach(var obj in mapData.Objects.Where(o=>o.FloorId==mapData.CurrentFloorId))
            {
                RectangleF r=MapObjectRect(obj);if(r.Width<2||r.Height<2)continue;
                Color fill=Color.FromArgb(85,117,139),edge=Color.FromArgb(205,220,229);
                if(!string.IsNullOrEmpty(obj.Color)){var parsed=Color.FromName(obj.Color);if(parsed.IsKnownColor||parsed.IsNamedColor)fill=parsed;}
                DrawMapObjectSymbol(g,obj,r,fill,edge);
                if(obj.Id==mapSelectedObjectId)
                {
                    using(var selected=new Pen(Palette.Accent,2f){DashStyle=DashStyle.Dash})
                        g.DrawRectangle(selected,r.X-2,r.Y-2,r.Width+4,r.Height+4);
                }
                if(obj.Kind!="text"&&r.Width>54&&r.Height>28)
                {
                    string label=string.IsNullOrWhiteSpace(obj.Name)?MapObjectName(obj.Kind):obj.Name;
                    using(var font=new Font("Segoe UI",7))
                        TextRenderer.DrawText(g,label,font,new Rectangle((int)r.X,(int)(r.Bottom-14),(int)r.Width,13),Color.White,TextFormatFlags.HorizontalCenter|TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
                }
            }
        }
        Control BuildMapEditor()
        {
            var outer=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,
                BackColor=Palette.Background,Margin=Padding.Empty,Padding=new Padding(5,3,5,3)};
            outer.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
            outer.RowStyles.Add(new RowStyle(SizeType.Absolute,39));
            outer.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            outer.RowStyles.Add(new RowStyle(SizeType.Absolute,28));
            // ToolStrip nativo oferece overflow em "»" quando necessário, sem
            // mostrar barras de rolagem horizontais nem ocultar ações importantes.
            var floors=MapCompactStrip();
            floors.Items.Add(MapStripSection("ANDAR"));
            mapFloorDown=MapStripButton("▼",(sender,e)=>StepMapFloor(-1),"Andar anterior");
            mapFloorUp=MapStripButton("▲",(sender,e)=>StepMapFloor(1),"Próximo andar");
            floorHeading=MapStripLabel("Andar 0",Palette.Text,true);
            floors.Items.Add(mapFloorDown);
            floors.Items.Add(floorHeading);
            floors.Items.Add(mapFloorUp);
            floors.Items.Add(new ToolStripSeparator());
            floors.Items.Add(MapStripMutation("+ Andar",(sender,e)=>AddMapFloor(),"Criar novo andar"));
            floors.Items.Add(MapStripMutation("Renomear",(sender,e)=>RenameMapFloor(),"Renomear andar"));
            floors.Items.Add(MapStripMutation("Excluir",(sender,e)=>RemoveMapFloor(),"Excluir andar"));
            floors.Items.Add(MapStripMutation("Dimensões",(sender,e)=>EditMapFloorSize(),"Alterar tamanho do andar"));
            floors.Items.Add(new ToolStripSeparator());
            mapFloorDimensions=MapStripLabel("",Palette.Muted,false);
            floors.Items.Add(mapFloorDimensions);
            outer.Controls.Add(floors,0,0);

            var tools=MapCompactStrip();
            mapEditToggleButton=MapStripButton("Habilitar edição",(sender,e)=>ToggleMapEditMode(),
                "Liberar ou bloquear mudanças na planta");
            tools.Items.Add(mapEditToggleButton);
            mapUndoButton=MapStripButton("Desfazer",(sender,e)=>UndoMapEdit(),
                "Reverter a última alteração (Ctrl+Z)");
            tools.Items.Add(mapUndoButton);
            // Uma única opção compacta evita criar outra barra horizontal.
            tools.Items.Add(BuildMapGridMenu());
            tools.Items.Add(new ToolStripSeparator());
            tools.Items.Add(MapStripMutation("+ Sala",(sender,e)=>AddMapRoom(),"Criar sala"));
            tools.Items.Add(MapStripMutation("Renomear sala",(sender,e)=>RenameMapRoom(),"Renomear a sala selecionada"));
            tools.Items.Add(MapStripMutation("Excluir sala",(sender,e)=>RemoveMapRoom(),"Excluir sala selecionada"));
            var objectMenu=new ToolStripDropDownButton("+ Objeto");
            foreach(var item in new[]{new string[]{"Mesa","table"},new string[]{"Cadeira","chair"},new string[]{"Parede","wall"},new string[]{"Porta","door"},new string[]{"Janela","window"},new string[]{"Quadro","board"},new string[]{"Projetor","projector"},new string[]{"Impressora","printer"},new string[]{"Armário","cabinet"},new string[]{"Texto","text"}})
            { string kind=item[1],caption=item[0]; var option=new ToolStripMenuItem(caption); option.Click+=(sender,e)=>PrepareMapObject(kind); objectMenu.DropDownItems.Add(option); }
            tools.Items.Add(objectMenu);
            tools.Items.Add(MapStripMutation("Excluir objeto",(sender,e)=>RemoveMapObject(),"Excluir objeto físico selecionado"));
            tools.Items.Add(new ToolStripSeparator());
            tools.Items.Add(MapStripMutation("+ PC",(sender,e)=>PreparePlaceMapPc(),"Posicionar computador no mapa"));
            tools.Items.Add(MapStripMutation("Mover PC",(sender,e)=>PrepareMoveMapPc(),"Mover o computador selecionado"));
            tools.Items.Add(MapStripMutation("Remover PC",(sender,e)=>RemoveMapPc(),"Remover do mapa sem excluir do cadastro"));
            tools.Items.Add(new ToolStripSeparator());
            tools.Items.Add(MapStripButton("Ajustar à tela",(sender,e)=>FitMapToView(),"Enquadrar salas e computadores na área visível"));
            mapFullscreenButton=MapStripButton("Tela cheia",(sender,e)=>ToggleMapFullscreen(),"Expandir o mapa; pressione Esc para sair");
            tools.Items.Add(mapFullscreenButton);
            outer.Controls.Add(tools,0,1);

            var center=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=3,RowCount=1,
                Margin=Padding.Empty,BackColor=Palette.Background};
            center.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            center.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,51));
            center.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute,240));
            mapSurface=new MapDrawingPanel{Dock=DockStyle.Fill,Margin=new Padding(0,0,2,0)};
            mapSurface.Paint+=DrawSchoolMap;
            mapSurface.MouseDown+=MapMouseDown;
            mapSurface.MouseMove+=MapMouseMove;
            mapSurface.MouseUp+=MapMouseUp;
            mapSurface.MouseLeave+=(s,e)=>{mapTooltipIp=null;hints.SetToolTip(mapSurface,string.Empty);HideMapScreenPreview();};
            mapSurface.MouseWheel+=MapMouseWheel;
            mapSurface.Disposed+=(s,e)=>{
                if(mapScreenPreviewTimer!=null){mapScreenPreviewTimer.Stop();mapScreenPreviewTimer.Dispose();mapScreenPreviewTimer=null;}
                if(mapScreenPreviewForm!=null&&!mapScreenPreviewForm.IsDisposed)mapScreenPreviewForm.Close();
                mapScreenPreviewForm=null;mapScreenPreviewIp=null;
            };
            mapSurface.KeyDown+=(sender,e)=>
            {
                if(e.KeyCode==Keys.Space){mapSpaceHeld=true;e.SuppressKeyPress=true;return;}
                if(e.Control&&e.KeyCode==Keys.Z){UndoMapEdit();e.SuppressKeyPress=true;return;}
                if(e.KeyCode!=Keys.Escape)return;
                if(!string.IsNullOrEmpty(mapPendingObjectKind)){mapPendingObjectKind=null;mapSurface.Cursor=Cursors.Default;UpdateMapEditUi();e.Handled=true;return;}
                if(mapFullscreen){ToggleMapFullscreen();e.Handled=true;return;}
                ResetMapInteraction();UpdateMapUi();e.Handled=true;
            };
            mapSurface.KeyUp+=(sender,e)=>{if(e.KeyCode==Keys.Space)mapSpaceHeld=false;};
            mapSurface.LostFocus+=(sender,e)=>mapSpaceHeld=false;
            mapSurface.DoubleClick+=(s,e)=>{
                var point=mapSurface.PointToClient(Cursor.Position);
                var pc=MapPcAt(ScreenToMap(point))??MapPcAtLabel(point);
                if(pc!=null){OpenMapHardware(pc.IP);return;}
                if(mapEditEnabled&&mapSelectedRoomId!=-1)RenameMapRoom();
            };
            center.Controls.Add(mapSurface,0,0);
            // Zoom lateral permanente. Não encobre PCs, salas ou alças de redimensionamento.
            var zoomRail=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,
                BackColor=Palette.Sidebar,Margin=Padding.Empty,Padding=new Padding(5,12,5,6)};
            zoomRail.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            zoomRail.RowStyles.Add(new RowStyle(SizeType.Absolute,40));
            zoomRail.RowStyles.Add(new RowStyle(SizeType.Absolute,40));
            zoomRail.RowStyles.Add(new RowStyle(SizeType.Absolute,45));
            zoomRail.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            var zoomIn=MapActionButton("+",(sender,e)=>ChangeMapZoom(1.2f),36);
            var zoomOut=MapActionButton("−",(sender,e)=>ChangeMapZoom(1f/1.2f),36);
            var zoomReset=MapActionButton("1:1",(sender,e)=>{
                mapZoom=1f;mapPanX=mapPanY=0f;mapSurface.Invalidate();},36);
            foreach(var b in new[]{zoomIn,zoomOut,zoomReset})
            {
                b.Dock=DockStyle.Fill;b.Margin=new Padding(1,1,1,4);
                b.Font=new Font("Segoe UI",b==zoomReset?8.0f:13f,FontStyle.Bold);
            }
            hints.SetToolTip(zoomIn,"Aumentar zoom");
            hints.SetToolTip(zoomOut,"Reduzir zoom");
            hints.SetToolTip(zoomReset,"Centralizar e restaurar zoom");
            zoomRail.Controls.Add(zoomIn,0,0);
            zoomRail.Controls.Add(zoomOut,0,1);
            zoomRail.Controls.Add(zoomReset,0,2);
            center.Controls.Add(zoomRail,1,0);
            var details=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=6,
                BackColor=Palette.Sidebar,Padding=new Padding(13,15,12,14),Margin=Padding.Empty};
            details.RowStyles.Add(new RowStyle(SizeType.Absolute,36));
            details.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute,61));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
            details.RowStyles.Add(new RowStyle(SizeType.Absolute,38));
            details.Controls.Add(new Label{Text="INFORMAÇÕES DO PC",Dock=DockStyle.Fill,
                Font=new Font("Segoe UI Semibold",10f),ForeColor=Palette.Text},0,0);
            mapPcInfo=new Label{Dock=DockStyle.Fill,ForeColor=Palette.Muted,
                Font=new Font("Segoe UI",9f),Text="Selecione um PC na planta para consultar detalhes.",
                Padding=new Padding(2,10,2,0)};
            details.Controls.Add(mapPcInfo,0,1);
            var labelPicker=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=2,
                Margin=Padding.Empty,Padding=new Padding(0,1,0,4)};
            labelPicker.RowStyles.Add(new RowStyle(SizeType.Absolute,22));
            labelPicker.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            labelPicker.Controls.Add(new Label{Text="RÓTULO NO MAPA",Dock=DockStyle.Fill,
                ForeColor=Palette.Muted,Font=new Font("Segoe UI",8f,FontStyle.Bold)},0,0);
            mapLabelModeSelector=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList,
                BackColor=Palette.Raised,ForeColor=Palette.Text,FlatStyle=FlatStyle.Flat,
                Font=new Font("Segoe UI",9f)};
            mapLabelModeSelector.Items.AddRange(new object[]{"Nome do PC","Usuário conectado","Endereço IP"});
            mapLabelModeSelector.SelectedIndexChanged+=(s,e)=>ChangeSelectedMapPcLabelMode();
            mapLabelModeSelector.SelectedIndex=0;
            mapLabelModeSelector.Enabled=false;
            labelPicker.Controls.Add(mapLabelModeSelector,0,1);
            details.Controls.Add(labelPicker,0,2);
            mapHardwareButton=MapActionButton("Propriedades",(s,e)=>{if(mapFocusedIp!=null)OpenMapHardware(mapFocusedIp);},190);
            mapHardwareButton.Dock=DockStyle.Fill;
            details.Controls.Add(mapHardwareButton,0,3);
            mapMoveButton=MapMutationButton("Mover PC",(s,e)=>PrepareMoveMapPc(),190);var oneMove=mapMoveButton;oneMove.Dock=DockStyle.Fill;
            details.Controls.Add(oneMove,0,4);
            mapRemoveButton=MapMutationButton("Remover do mapa",(s,e)=>RemoveMapPc(),190);var remove=mapRemoveButton;remove.Dock=DockStyle.Fill;
            details.Controls.Add(remove,0,5);
            center.Controls.Add(details,2,0);
            outer.Controls.Add(center,0,2);
            mapHint=new Label{Dock=DockStyle.Fill,ForeColor=Palette.Muted,
                BackColor=Palette.Sidebar,Padding=new Padding(11,5,0,0),
                Font=new Font("Segoe UI",8.3f),TextAlign=ContentAlignment.MiddleLeft,
                Text="Andar: arraste as bordas para redimensionar • Shift + arrastar: selecionar PCs • Zoom à direita ou com a rodinha"};
            outer.Controls.Add(mapHint,0,3);
            mapEditor=new Panel{Dock=DockStyle.Fill,BackColor=Palette.Background};
            mapEditor.Controls.Add(outer);
            UpdateMapUi();UpdateMapEditUi();
            return mapEditor;
        }
        // Realce discreto próprio para botões do mapa, sem o gradiente clássico
        // aplicado automaticamente pelo tema do Windows.
        sealed class MapToolbarRenderer : ToolStripProfessionalRenderer
        {
            internal MapToolbarRenderer():base(new MapStripColors()){}
            protected override void OnRenderButtonBackground(ToolStripItemRenderEventArgs e)
            {
                var item=e.Item as ToolStripButton;
                if(item==null){base.OnRenderButtonBackground(e);return;}
                bool marked=item.Checked;
                bool highlighted=item.Selected||item.Pressed;
                var r=new Rectangle(1,1,Math.Max(2,item.Width-3),Math.Max(2,item.Height-3));
                e.Graphics.SmoothingMode=SmoothingMode.AntiAlias;
                using(var path=GraphicsUi.Round(r,6))
                using(var brush=new SolidBrush(!item.Enabled?Palette.Surface:
                    marked?Palette.AccentSoft:highlighted?Palette.Hover:Palette.Raised))
                using(var pen=new Pen(marked?Palette.Accent:Palette.Border,0.9f))
                {e.Graphics.FillPath(brush,path);e.Graphics.DrawPath(pen,path);}
            }
        }
        // Visual consistente com o Master: faixas fixas sem rolagem horizontal.
        // Ações que não couberem continuam acessíveis pelo chevron » do ToolStrip.
        sealed class MapStripColors : ProfessionalColorTable
        {
            public override Color ToolStripGradientBegin { get { return Palette.Surface; } }
            public override Color ToolStripGradientMiddle { get { return Palette.Surface; } }
            public override Color ToolStripGradientEnd { get { return Palette.Surface; } }
            public override Color ToolStripBorder { get { return Palette.Border; } }
            public override Color ToolStripDropDownBackground { get { return Palette.Surface; } }
            public override Color ButtonSelectedGradientBegin { get { return Palette.Hover; } }
            public override Color ButtonSelectedGradientMiddle { get { return Palette.Hover; } }
            public override Color ButtonSelectedGradientEnd { get { return Palette.Hover; } }
            public override Color ButtonPressedGradientBegin { get { return Palette.AccentSoft; } }
            public override Color ButtonPressedGradientMiddle { get { return Palette.AccentSoft; } }
            public override Color ButtonPressedGradientEnd { get { return Palette.AccentSoft; } }
            public override Color ButtonCheckedGradientBegin { get { return Palette.AccentSoft; } }
            public override Color ButtonCheckedGradientMiddle { get { return Palette.AccentSoft; } }
            public override Color ButtonCheckedGradientEnd { get { return Palette.AccentSoft; } }
            public override Color MenuBorder { get { return Palette.Border; } }
            public override Color MenuItemSelected { get { return Palette.Hover; } }
            public override Color SeparatorDark { get { return Palette.Border; } }
            public override Color SeparatorLight { get { return Palette.Surface; } }
        }
        ToolStrip MapCompactStrip()
        {
            var bar=new ToolStrip{
                Dock=DockStyle.Fill,AutoSize=false,GripStyle=ToolStripGripStyle.Hidden,
                LayoutStyle=ToolStripLayoutStyle.HorizontalStackWithOverflow,CanOverflow=true,
                BackColor=Palette.Surface,ForeColor=Palette.Text,
                Renderer=new MapToolbarRenderer(),
                Padding=new Padding(7,2,7,2),Margin=new Padding(0,0,0,3)
            };
            return bar;
        }
        ToolStripButton MapStripButton(string caption,EventHandler click,string tooltip)
        {
            var button=new ToolStripButton(caption){
                AutoSize=true,DisplayStyle=ToolStripItemDisplayStyle.Text,
                Font=new Font("Segoe UI",9f),ForeColor=Palette.Text,
                BackColor=Palette.Raised,Padding=new Padding(8,5,8,5),
                Margin=new Padding(2,2,2,2),ToolTipText=tooltip,
                Overflow=ToolStripItemOverflow.AsNeeded
            };
            if(click!=null)button.Click+=click;
            return button;
        }
        ToolStripButton MapStripMutation(string caption,EventHandler click,string tooltip)
        {
            var item=MapStripButton(caption,click,tooltip);
            mapMutationItems.Add(item);
            return item;
        }
        ToolStripLabel MapStripLabel(string caption,Color color,bool strong)
        {
            return new ToolStripLabel(caption){
                ForeColor=color,Font=new Font("Segoe UI",strong?9.0f:8.5f,
                    strong?FontStyle.Bold:FontStyle.Regular),
                Margin=new Padding(5,1,5,1),Padding=new Padding(2,4,2,4),
                Overflow=ToolStripItemOverflow.AsNeeded
            };
        }
        ToolStripLabel MapStripSection(string caption)
        {
            return MapStripLabel(caption,Palette.Muted,true);
        }
        Button MapActionButton(string caption,EventHandler click,int width)
        {
            var button=Button(caption,click);
            button.Width=width;button.Height=34;
            button.Margin=new Padding(3,2,3,2);
            button.Font=new Font("Segoe UI",9f);
            return button;
        }
        ToolStripDropDownButton BuildMapGridMenu()
        {
            mapGridMenu=new ToolStripDropDownButton("Grade"){
                DisplayStyle=ToolStripItemDisplayStyle.Text,
                Font=new Font("Segoe UI",8.6f),ForeColor=Palette.Text,
                BackColor=Palette.Raised,Padding=new Padding(7,4,7,4),
                Margin=new Padding(2,2,2,2),Overflow=ToolStripItemOverflow.AsNeeded,
                ToolTipText="Grade magnética: encaixe, exibição e espaçamento"
            };
            mapGridMenu.DropDown.BackColor=Palette.Surface;
            mapGridMenu.DropDown.ForeColor=Palette.Text;
            mapSnapItem=new ToolStripMenuItem("Encaixar PCs na grade") {
                CheckOnClick=true,ForeColor=Palette.Text,BackColor=Palette.Surface
            };
            mapSnapItem.Click+=(sender,e)=>{
                mapData.SnapToGrid=mapSnapItem.Checked;
                SaveSchoolMap();UpdateMapGridUi();
            };
            mapShowGridItem=new ToolStripMenuItem("Mostrar linhas da grade") {
                CheckOnClick=true,ForeColor=Palette.Text,BackColor=Palette.Surface
            };
            mapShowGridItem.Click+=(sender,e)=>{
                mapData.ShowGrid=mapShowGridItem.Checked;
                SaveSchoolMap();UpdateMapGridUi();
            };
            mapGridMenu.DropDownItems.Add(mapSnapItem);
            mapGridMenu.DropDownItems.Add(mapShowGridItem);
            mapGridMenu.DropDownItems.Add(new ToolStripSeparator());
            foreach(int spacing in new[]{10,20,40,80})
            {
                int fixedSpacing=spacing;
                var item=new ToolStripMenuItem(spacing+" unidades") {
                    ForeColor=Palette.Text,BackColor=Palette.Surface
                };
                item.Click+=(sender,e)=>{
                    mapData.GridSpacing=fixedSpacing;
                    SaveSchoolMap();UpdateMapGridUi();
                };
                mapGridSpacingItems[spacing]=item;
                mapGridMenu.DropDownItems.Add(item);
            }
            UpdateMapGridUi();
            return mapGridMenu;
        }
        void UpdateMapGridUi()
        {
            if(mapData==null)return;
            bool snap=mapData.SnapToGrid==true;
            if(mapSnapItem!=null)mapSnapItem.Checked=snap;
            if(mapShowGridItem!=null)mapShowGridItem.Checked=mapData.ShowGrid==true;
            foreach(var option in mapGridSpacingItems)
                option.Value.Checked=option.Key==mapData.GridSpacing;
            if(mapGridMenu!=null)
            {
                mapGridMenu.Text="Grade "+(snap?"ON":"OFF")+" · "+mapData.GridSpacing;
                mapGridMenu.ToolTipText=snap?
                    "Encaixe magnético ligado • Segure Alt para ignorar temporariamente":
                    "Encaixe magnético desligado • Abra para configurar";
            }
            if(mapSurface!=null)mapSurface.Invalidate();
        }
        bool IsMapSnapping()
        {
            return mapEditEnabled&&mapData!=null&&mapData.SnapToGrid==true&&
                (ModifierKeys&Keys.Alt)!=Keys.Alt;
        }
        // Arredonda ao ponto da grade que também pertence à área válida do andar.
        // Assim um PC não pode ser colocado fora da planta perto das bordas.
        static float SnapMapAxis(float value,float minimum,float maximum,int spacing)
        {
            value=Clamp(value,minimum,maximum);
            if(spacing<=0)return value;
            float first=(float)Math.Ceiling(minimum/spacing)*spacing;
            float last=(float)Math.Floor(maximum/spacing)*spacing;
            if(first>last)return value;
            float snapped=(float)Math.Round(value/spacing,MidpointRounding.AwayFromZero)*spacing;
            return Clamp(snapped,first,last);
        }
        PointF SnapMapPcPoint(PointF point)
        {
            point=ClampMapPoint(point);
            if(!IsMapSnapping())return point;
            int unit=mapData.GridSpacing;
            return new PointF(SnapMapAxis(point.X,10,MapWorldWidth-10,unit),
                SnapMapAxis(point.Y,10,MapWorldHeight-10,unit));
        }
        void UpdateMapUi()
        {
            if(mapData==null||floorHeading==null)return;
            var current=CurrentMapFloor;
            var ordered=mapData.Floors.OrderBy(f=>f.Level).ToArray();
            int index=Array.FindIndex(ordered,f=>f.Id==current.Id);
            floorHeading.Text=current.Name+"  ("+(index+1)+"/"+ordered.Length+")";
            UpdateFloorDimensionsLabel();
            UpdateMapGridUi();
            mapFloorDown.Enabled=index>0;mapFloorUp.Enabled=index<ordered.Length-1;
            UpdateMapDetails();
            if(mapSurface!=null)mapSurface.Invalidate();
        }
        void UpdateFloorDimensionsLabel()
        {
            if(mapFloorDimensions!=null&&CurrentMapFloor!=null)
                mapFloorDimensions.Text=Math.Round(MapWorldWidth)+" × "+Math.Round(MapWorldHeight)+" un.";
        }
        void EditMapFloorSize()
        {
            if(!mapEditEnabled)return;
            var floor=CurrentMapFloor;
            if(floor==null)return;
            using(var dialog=new Form{Text="Dimensões do andar — "+floor.Name,
                StartPosition=FormStartPosition.CenterParent,ClientSize=new Size(490,250),
                FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,
                AutoScaleMode=AutoScaleMode.Dpi,BackColor=Palette.Surface,ForeColor=Palette.Text})
            {
                ModernTitleBar.Attach(dialog);
                dialog.Controls.Add(new Label{Text="Informe o tamanho da área 2D do andar:",
                    Location=new Point(20,19),Size=new Size(450,27),ForeColor=Palette.Text,
                    Font=new Font("Segoe UI",10,FontStyle.Bold)});
                dialog.Controls.Add(new Label{Text="Largura",Location=new Point(20,60),Size=new Size(95,28),
                    ForeColor=Palette.Text});
                var width=new NumericUpDown{Location=new Point(114,56),Size=new Size(112,28),
                    Minimum=(decimal)MapMinWidth,Maximum=(decimal)MapMaxWidth,Increment=50,
                    Value=(decimal)floor.Width,BackColor=Palette.Raised,ForeColor=Palette.Text,
                    ThousandsSeparator=true};
                dialog.Controls.Add(width);
                dialog.Controls.Add(new Label{Text="Altura",Location=new Point(250,60),Size=new Size(70,28),
                    ForeColor=Palette.Text});
                var height=new NumericUpDown{Location=new Point(316,56),Size=new Size(112,28),
                    Minimum=(decimal)MapMinHeight,Maximum=(decimal)MapMaxHeight,Increment=50,
                    Value=(decimal)floor.Height,BackColor=Palette.Raised,ForeColor=Palette.Text,
                    ThousandsSeparator=true};
                dialog.Controls.Add(height);
                var scaleContent=new CheckBox{Text="Escalar salas e PCs proporcionalmente",
                    Location=new Point(20,102),Size=new Size(435,27),Checked=false,
                    ForeColor=Palette.Text,BackColor=Palette.Surface};
                dialog.Controls.Add(scaleContent);
                dialog.Controls.Add(new Label{Text="Desmarcado: aumenta a área livre sem mover as salas. " +
                    "Marcado: ajusta posições e tamanhos de tudo. Medidas em unidades do mapa.",
                    Location=new Point(20,133),Size=new Size(445,51),
                    ForeColor=Palette.Muted,Font=new Font("Segoe UI",9)});
                var cancel=MapActionButton("Cancelar",(s,e)=>dialog.Close(),115);
                cancel.Location=new Point(218,184);dialog.Controls.Add(cancel);
                var apply=MapActionButton("Aplicar",(s,e)=>{
                    if(SetCurrentFloorSize((float)width.Value,(float)height.Value,scaleContent.Checked))
                    {dialog.DialogResult=DialogResult.OK;dialog.Close();}
                },115);
                apply.Location=new Point(350,184);dialog.Controls.Add(apply);
                dialog.AcceptButton=apply;dialog.CancelButton=cancel;
                dialog.ShowDialog(this);
            }
        }
        bool SetCurrentFloorSize(float newWidth,float newHeight,bool scaleContents)
        {
            if(!mapEditEnabled)return false;
            var floor=CurrentMapFloor;
            if(floor==null)return false;
            float beforeW=floor.Width,beforeH=floor.Height;
            if(Math.Abs(newWidth-beforeW)<0.01f&&Math.Abs(newHeight-beforeH)<0.01f)return true;
            if(!scaleContents)
            {
                var needed=MinimumFloorSizeForContents(floor);
                if(newWidth<needed.Width||newHeight<needed.Height)
                {
                    UiMessage.Show(this,
                        "Esse tamanho deixaria salas ou computadores fora da planta.\n\n"+
                        "Mínimo com os elementos atuais: "+Math.Ceiling(needed.Width)+" × "+
                        Math.Ceiling(needed.Height)+".\n\nAumente as medidas ou marque " +
                        "'Escalar salas e PCs proporcionalmente'.",
                        "Limites do andar",MessageBoxButtons.OK,MessageBoxIcon.Information);
                    return false;
                }
            }
            var oldRooms=floor.Rooms.ToDictionary(r=>r.Id,
                r=>new RectangleF(r.X,r.Y,r.Width,r.Height));
            var oldPcs=mapData.Computers.Where(pc=>pc.FloorId==floor.Id)
                .ToDictionary(pc=>pc.IP,pc=>new PointF(pc.X,pc.Y));
            string before=CaptureMapState();
            ResizeMapFloorContents(floor,newWidth,newHeight,beforeW,beforeH,oldRooms,oldPcs,scaleContents);
            CommitMapEdit(before);SaveSchoolMap();UpdateMapUi();
            return true;
        }
        SizeF MinimumFloorSizeForContents(MapFloorData floor)
        {
            float width=MapMinWidth,height=MapMinHeight;
            foreach(var room in floor.Rooms)
            {
                width=Math.Max(width,room.X+room.Width+10f);
                height=Math.Max(height,room.Y+room.Height+10f);
            }
            foreach(var pc in mapData.Computers.Where(p=>p.FloorId==floor.Id))
            {
                width=Math.Max(width,pc.X+15f);
                height=Math.Max(height,pc.Y+15f);
            }
            return new SizeF(width,height);
        }
        // A mesma rotina vale para medidas exatas e para o arrasto das bordas.
        // Os valores originais ficam congelados durante o arrasto, evitando deriva.
        void ResizeMapFloorContents(MapFloorData floor,float width,float height,
            float baseWidth,float baseHeight,Dictionary<int,RectangleF> originals,
            Dictionary<string,PointF> originalPcs,bool scaleContents)
        {
            if(!scaleContents)
            {
                var minimum=MinimumFloorSizeForContents(floor);
                width=Clamp(width,Math.Max(MapMinWidth,minimum.Width),MapMaxWidth);
                height=Clamp(height,Math.Max(MapMinHeight,minimum.Height),MapMaxHeight);
            }
            else
            {
                width=Clamp(width,MapMinWidth,MapMaxWidth);
                height=Clamp(height,MapMinHeight,MapMaxHeight);
            }
            float ratioX=width/baseWidth,ratioY=height/baseHeight;
            floor.Width=width;floor.Height=height;
            if(scaleContents)
            {
                foreach(var room in floor.Rooms)
                {
                    RectangleF start;
                    if(!originals.TryGetValue(room.Id,out start))continue;
                    room.X=start.X*ratioX;room.Y=start.Y*ratioY;
                    room.Width=start.Width*ratioX;room.Height=start.Height*ratioY;
                }
                foreach(var place in mapData.Computers.Where(pc=>pc.FloorId==floor.Id))
                {
                    PointF start;
                    if(!originalPcs.TryGetValue(place.IP,out start))continue;
                    place.X=start.X*ratioX;place.Y=start.Y*ratioY;
                }
            }
            UpdateFloorDimensionsLabel();
            if(mapSurface!=null)mapSurface.Invalidate();
        }
        // Rótulos independentes para cada PC. Os mapas anteriores continuam com o nome padrão.
        static string NormalizeMapLabelMode(string mode)
        {
            return mode=="user"||mode=="ip"?mode:"pc";
        }
        static int MapLabelModeIndex(string mode)
        {
            switch(NormalizeMapLabelMode(mode))
            {
                case "user":return 1;
                case "ip":return 2;
                default:return 0;
            }
        }
        static string MapLabelModeFromIndex(int index)
        {
            return index==1?"user":index==2?"ip":"pc";
        }
        string GetMapPcLabel(MapPcData place,PcInfo pc)
        {
            switch(NormalizeMapLabelMode(place.LabelMode))
            {
                case "ip":return place.IP??"";
                case "user":return pc.Online&&!string.IsNullOrWhiteSpace(pc.UserName)?
                    pc.UserName:"Usuário indisponível";
                default:return pc.DisplayName;
            }
        }
        void ChangeSelectedMapPcLabelMode()
        {
            if(mapLabelModeSyncing||!mapEditEnabled||mapLabelModeSelector==null||
                mapLabelModeSelector.SelectedIndex<0||mapData==null)return;
            var place=mapData.Computers.FirstOrDefault(p=>p.IP==mapFocusedIp&&
                p.FloorId==mapData.CurrentFloorId);
            if(place==null)return;
            string next=MapLabelModeFromIndex(mapLabelModeSelector.SelectedIndex);
            if(NormalizeMapLabelMode(place.LabelMode)==next)return;
            string before=CaptureMapState();
            place.LabelMode=next;
            CommitMapEdit(before);SaveSchoolMap();UpdateMapDetails();mapSurface.Invalidate();
            if(mapHint!=null)mapHint.Text="Rótulo do PC atualizado e salvo. Use Desfazer para voltar.";
        }
        void UpdateMapDetails()
        {
            if(mapPcInfo==null)return;
            MapPcData place=mapData.Computers.FirstOrDefault(p=>p.IP==mapFocusedIp&&p.FloorId==mapData.CurrentFloorId);
            PcInfo pc=ResolveMapPc(place);
            if(place==null||pc==null)
            {
                mapPcInfo.Text=mapEditEnabled?
                    "Modo edição ativo.\n\nSelecione um PC ou sala para mover e redimensionar.\n\nUse Desfazer para recuperar a alteração anterior.":
                    "Modo visualização.\n\nSelecione um PC para consultar dados e componentes.\n\nHabilite edição para alterar salas, andares e posições.";
                if(mapHardwareButton!=null)mapHardwareButton.Enabled=false;
                if(mapLabelModeSelector!=null)
                {
                    mapLabelModeSyncing=true;
                    mapLabelModeSelector.SelectedIndex=0;
                    mapLabelModeSelector.Enabled=false;
                    mapLabelModeSyncing=false;
                }
                return;
            }
            if(mapLabelModeSelector!=null)
            {
                mapLabelModeSyncing=true;
                mapLabelModeSelector.SelectedIndex=MapLabelModeIndex(place.LabelMode);
                mapLabelModeSelector.Enabled=mapEditEnabled;
                mapLabelModeSyncing=false;
            }
            var room=MapRoomAt(new PointF(place.X,place.Y));
            mapPcInfo.Text=pc.DisplayName+"\n\n"+pc.IP+"\n"+
                (pc.Online?"● Online":"○ Offline")+"\n\nGrupo: "+(pc.Group??"—")+
                "\nUsuário: "+(pc.Online&&!string.IsNullOrWhiteSpace(pc.UserName)?pc.UserName:"—")+
                "\nSala: "+(room==null?"Não definida":room.Name)+
                "\nAndar: "+CurrentMapFloor.Name+"\n\nSelecione Propriedades para consultar CPU, RAM, placa-mãe e armazenamento.";
            if(mapHardwareButton!=null)mapHardwareButton.Enabled=true;
        }
        void StepMapFloor(int direction)
        {
            var floors=mapData.Floors.OrderBy(f=>f.Level).ToArray();
            int index=Array.FindIndex(floors,f=>f.Id==mapData.CurrentFloorId);
            int destination=index+direction;
            if(destination<0||destination>=floors.Length)return;
            mapData.CurrentFloorId=floors[destination].Id;
            selectedIps.Clear();ResetMapInteraction();SaveSchoolMap();UpdateMapUi();RenderSelection();
        }
        void AddMapFloor()
        {
            if(!mapEditEnabled)return;
            string before=CaptureMapState();
            int level=mapData.Floors.Select(f=>f.Level).DefaultIfEmpty(-1).Max()+1;
            int id=mapData.Floors.Select(f=>f.Id).DefaultIfEmpty(-1).Max()+1;
            var template=CurrentMapFloor;
            var floor=new MapFloorData{Id=id,Level=level,Name="Andar +"+level,
                Width=template==null?MapDefaultWidth:template.Width,
                Height=template==null?MapDefaultHeight:template.Height};
            mapData.Floors.Add(floor);mapData.CurrentFloorId=id;
            selectedIps.Clear();ResetMapInteraction();CommitMapEdit(before);SaveSchoolMap();UpdateMapUi();RenderSelection();
        }
        void RenameMapFloor()
        {
            if(!mapEditEnabled)return;
            var floor=CurrentMapFloor;string name=AskMapName("Nome do andar",floor.Name);
            if(name==null)return;
            string before=CaptureMapState();
            floor.Name=name;CommitMapEdit(before);SaveSchoolMap();UpdateMapUi();
        }
        void RemoveMapFloor()
        {
            if(!mapEditEnabled)return;
            if(mapData.Floors.Count==1){UiMessage.Show("É necessário manter pelo menos um andar.");return;}
            var floor=CurrentMapFloor;
            int computers=mapData.Computers.Count(p=>p.FloorId==floor.Id);
            string message="Excluir o andar '"+floor.Name+"' e suas "+floor.Rooms.Count+" sala(s)?"+
                "\n\n"+computers+" PC(s) serão removidos apenas do mapa. Eles continuarão cadastrados no Master.";
            if(UiMessage.Show(this,message,"Confirmar exclusão do andar",MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            string before=CaptureMapState();
            mapData.Floors.Remove(floor);
            mapData.Computers.RemoveAll(p=>p.FloorId==floor.Id);
            mapData.CurrentFloorId=mapData.Floors.OrderBy(f=>f.Level).First().Id;
            selectedIps.Clear();ResetMapInteraction();CommitMapEdit(before);SaveSchoolMap();UpdateMapUi();RenderSelection();
        }
        void AddMapRoom()
        {
            if(!mapEditEnabled)return;
            string before=CaptureMapState();
            var floor=CurrentMapFloor;
            int n=floor.Rooms.Count+1;
            var room=new MapRoomData{Id=mapData.NextRoomId++,Name="Sala "+n,
                X=75+((n-1)%4)*180,Y=75+((n-1)/4%3)*150,Width=175,Height=128};
            room.X=Math.Min(room.X,MapWorldWidth-room.Width-12);
            room.Y=Math.Min(room.Y,MapWorldHeight-room.Height-12);
            floor.Rooms.Add(room);mapSelectedRoomId=room.Id;mapFocusedIp=null;
            CommitMapEdit(before);SaveSchoolMap();UpdateMapUi();
        }
        void RenameMapRoom()
        {
            if(!mapEditEnabled)return;
            var room=SelectedMapRoom();
            if(room==null){UiMessage.Show("Clique em uma sala no mapa para selecioná-la.");return;}
            var name=AskMapName("Nome da sala",room.Name);
            if(name==null)return;
            string before=CaptureMapState();
            room.Name=name;CommitMapEdit(before);SaveSchoolMap();UpdateMapUi();
        }
        void RemoveMapRoom()
        {
            if(!mapEditEnabled)return;
            var room=SelectedMapRoom();
            if(room==null){UiMessage.Show("Selecione uma sala no mapa.");return;}
            if(UiMessage.Show(this,"Remover a sala '"+room.Name+"'? Os PCs continuarão posicionados no mapa.",
                "Excluir sala",MessageBoxButtons.YesNo,MessageBoxIcon.Warning,
                MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            string before=CaptureMapState();
            CurrentMapFloor.Rooms.Remove(room);mapSelectedRoomId=-1;
            CommitMapEdit(before);SaveSchoolMap();UpdateMapUi();
        }
        MapRoomData SelectedMapRoom(){return CurrentMapFloor.Rooms.FirstOrDefault(r=>r.Id==mapSelectedRoomId);}
        string AskMapName(string title,string initial)
        {
            using(var dialog=new Form{Text=title,Size=new Size(425,170),MinimumSize=new Size(425,170),
                MaximumSize=new Size(425,170),StartPosition=FormStartPosition.CenterParent,
                FormBorderStyle=FormBorderStyle.FixedDialog,MaximizeBox=false,MinimizeBox=false,
                BackColor=Palette.Surface,ForeColor=Palette.Text})
            {
                ModernTitleBar.Attach(dialog);
                var value=new TextBox{Left=18,Top=18,Width=370,Text=initial,MaxLength=75,
                    BackColor=Palette.Raised,ForeColor=Palette.Text};dialog.Controls.Add(value);
                var ok=MapActionButton("Salvar",null,108);ok.Location=new Point(275,65);
                ok.Click+=(s,e)=>{if(string.IsNullOrWhiteSpace(value.Text)){UiMessage.Show("Informe um nome.");return;}
                    dialog.DialogResult=DialogResult.OK;dialog.Close();};
                dialog.Controls.Add(ok);
                var cancel=MapActionButton("Cancelar",(s,e)=>dialog.Close(),108);cancel.Location=new Point(155,65);
                dialog.Controls.Add(cancel);dialog.AcceptButton=ok;dialog.CancelButton=cancel;
                value.SelectAll();value.Focus();
                return dialog.ShowDialog(this)==DialogResult.OK?value.Text.Trim():null;
            }
        }
        void PreparePlaceMapPc()
        {
            if(!mapEditEnabled)return;
            var options=devices.Values.Where(pc=>!mapData.Computers.Any(p=>p.IP==pc.IP))
                .OrderBy(pc=>pc.DisplayName).ToList();
            if(options.Count==0)
            {
                UiMessage.Show("Todos os computadores cadastrados já estão no mapa.\n\n"+
                    "Cadastre novos computadores pela descoberta ou por Configurações.");return;
            }
            using(var dialog=new Form{Text="Adicionar PC ao mapa",Size=new Size(430,440),
                StartPosition=FormStartPosition.CenterParent,BackColor=Palette.Surface,
                ForeColor=Palette.Text,MinimumSize=new Size(350,310)})
            {
                ModernTitleBar.Attach(dialog);
                var host=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(14)};
                host.RowStyles.Add(new RowStyle(SizeType.Absolute,40));
                host.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                host.RowStyles.Add(new RowStyle(SizeType.Absolute,25));
                host.RowStyles.Add(new RowStyle(SizeType.Absolute,37));
                host.RowStyles.Add(new RowStyle(SizeType.Absolute,44));
                host.Controls.Add(new Label{Text="Selecione o computador e clique na posição desejada no mapa.",
                    Dock=DockStyle.Fill,ForeColor=Palette.Muted},0,0);
                var list=new ListBox{Dock=DockStyle.Fill,BackColor=Palette.Raised,ForeColor=Palette.Text,
                    Font=new Font("Segoe UI",10)};
                foreach(var pc in options)list.Items.Add(pc.DisplayName+"    ("+pc.IP+")");
                if(list.Items.Count>0)list.SelectedIndex=0;
                host.Controls.Add(list,0,1);
                host.Controls.Add(new Label{Text="Mostrar no mapa",Dock=DockStyle.Fill,
                    ForeColor=Palette.Muted,Font=new Font("Segoe UI",9,FontStyle.Bold)},0,2);
                var labelMode=new ComboBox{Dock=DockStyle.Fill,DropDownStyle=ComboBoxStyle.DropDownList,
                    BackColor=Palette.Raised,ForeColor=Palette.Text,FlatStyle=FlatStyle.Flat,
                    Font=new Font("Segoe UI",10)};
                labelMode.Items.AddRange(new object[]{"Nome do PC","Usuário conectado","Endereço IP"});
                labelMode.SelectedIndex=0;
                host.Controls.Add(labelMode,0,3);
                var confirm=MapActionButton("Posicionar no mapa",(s,e)=>{
                    if(list.SelectedIndex<0)return;
                    mapPendingIp=options[list.SelectedIndex].IP;
                    mapPendingLabelMode=MapLabelModeFromIndex(labelMode.SelectedIndex);
                    mapMovingOne=false;
                    mapHint.Text="Clique no mapa para posicionar "+options[list.SelectedIndex].DisplayName+". ESC cancela.";
                    mapSurface.Cursor=Cursors.Cross;
                    dialog.DialogResult=DialogResult.OK;
                    dialog.Close();
                },185);
                confirm.Dock=DockStyle.Right;host.Controls.Add(confirm,0,4);
                dialog.Controls.Add(host);dialog.AcceptButton=confirm;dialog.ShowDialog(this);
            }
        }
        void PrepareMoveMapPc()
        {
            if(!mapEditEnabled)return;
            var onFloor=mapData.Computers.Where(p=>p.FloorId==mapData.CurrentFloorId&&selectedIps.Contains(p.IP)).ToArray();
            if(onFloor.Length!=1)
            {
                UiMessage.Show("Selecione exatamente um PC deste andar para usar o comando Mover PC.",
                    "Mover computador",MessageBoxButtons.OK,MessageBoxIcon.Information);return;
            }
            mapPendingIp=onFloor[0].IP;mapMovingOne=true;mapFocusedIp=mapPendingIp;
            mapHint.Text="Clique na nova posição de "+devices[mapPendingIp].DisplayName+". ESC cancela.";
            mapSurface.Cursor=Cursors.Cross;mapSurface.Focus();mapSurface.Invalidate();
        }
        void RemoveMapPc()
        {
            if(!mapEditEnabled)return;
            var onFloor=mapData.Computers.Where(p=>p.FloorId==mapData.CurrentFloorId&&selectedIps.Contains(p.IP)).ToArray();
            if(onFloor.Length==0){UiMessage.Show("Selecione um PC no mapa.");return;}
            string message="Remover "+onFloor.Length+" PC(s) do mapa?\n\n"+
                "O cadastro e os comandos remotos desses computadores serão preservados.";
            if(UiMessage.Show(this,message,"Confirmar remoção",MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            string before=CaptureMapState();
            foreach(var pc in onFloor){mapData.Computers.Remove(pc);selectedIps.Remove(pc.IP);}
            mapFocusedIp=null;mapPendingIp=null;
            CommitMapEdit(before);SaveSchoolMap();UpdateMapUi();RenderSelection();
        }
        void ResetMapInteraction()
        {
            // Escape ou conclusão da edição durante um arrasto descartam o movimento
            // incompleto, evitando alterações que não aparecem na pilha Desfazer.
            if(mapGestureSnapshot!=null&&mapAction!=MapAction.None&&
                mapAction!=MapAction.Selection&&mapAction!=MapAction.Pan)
            {
                try
                {
                    var hardware=mapData.HardwareCache;
                    var original=Protocol.Json.Deserialize<SchoolMapData>(mapGestureSnapshot);
                    if(original!=null){original.HardwareCache=hardware;mapData=original;}
                }
                catch(Exception ex){Log("Falha ao cancelar arrasto do mapa: "+ex.Message);}
            }
            mapAction=MapAction.None;mapSelectedRoomId=-1;mapFocusedIp=null;
            mapPendingIp=null;mapPendingLabelMode="pc";mapMovingOne=false;mapDragAnchorIp=null;
            mapResizeMask=0;mapFloorResizeMask=0;
            mapGestureSnapshot=null;mapChanged=false;
            UpdateFloorDimensionsLabel();
            if(mapSurface!=null){mapSurface.Cursor=Cursors.Default;mapSurface.Invalidate();}
            if(mapHint!=null)mapHint.Text=mapEditEnabled?
                "EDIÇÃO ATIVA • Arraste salas e PCs • Shift: seleção por área • Ctrl+Z: desfazer":
                "VISUALIZAÇÃO • Selecione PCs e consulte propriedades • Use Habilitar edição para modificar o mapa";
        }
        void ChangeMapZoom(float factor)
        {
            ChangeMapZoomAt(factor,mapSurface==null?Point.Empty:new Point(mapSurface.ClientSize.Width/2,mapSurface.ClientSize.Height/2));
        }
        void ChangeMapZoomAt(float factor,Point anchor)
        {
            if(mapSurface==null)return;
            PointF world=ScreenToMap(anchor);
            mapZoom=Math.Max(0.65f,Math.Min(3.0f,mapZoom*factor));
            float scale=MapScale();
            mapPanX=anchor.X-(mapSurface.ClientSize.Width-MapWorldWidth*scale)/2-world.X*scale;
            mapPanY=anchor.Y-(mapSurface.ClientSize.Height-MapWorldHeight*scale)/2-world.Y*scale;
            mapSurface.Invalidate();
        }
        void MapMouseWheel(object sender,MouseEventArgs e){ChangeMapZoomAt(e.Delta>0?1.15f:1/1.15f,e.Location);}
        void FitMapToView()
        {
            if(mapSurface==null||CurrentMapFloor==null||mapSurface.ClientSize.Width<80||mapSurface.ClientSize.Height<80)return;
            RectangleF bounds=RectangleF.Empty;
            foreach(var room in CurrentMapFloor.Rooms)
            {
                var r=new RectangleF(room.X,room.Y,room.Width,room.Height);
                bounds=bounds.IsEmpty?r:RectangleF.Union(bounds,r);
            }
            foreach(var pc in mapData.Computers.Where(x=>x.FloorId==mapData.CurrentFloorId))
            {
                var r=new RectangleF(pc.X-28,pc.Y-28,56,56);
                bounds=bounds.IsEmpty?r:RectangleF.Union(bounds,r);
            }
            if(bounds.IsEmpty)bounds=new RectangleF(0,0,MapWorldWidth,MapWorldHeight);
            bounds.Inflate(35,35);
            float baseScale=Math.Min((mapSurface.ClientSize.Width-24f)/MapWorldWidth,
                (mapSurface.ClientSize.Height-24f)/MapWorldHeight);
            float desired=Math.Min((mapSurface.ClientSize.Width-48f)/Math.Max(1,bounds.Width),
                (mapSurface.ClientSize.Height-48f)/Math.Max(1,bounds.Height));
            mapZoom=Math.Max(0.65f,Math.Min(3f,desired/Math.Max(0.001f,baseScale)));
            float scale=MapScale();
            float centerX=bounds.Left+bounds.Width/2f,centerY=bounds.Top+bounds.Height/2f;
            mapPanX=(MapWorldWidth/2f-centerX)*scale;
            mapPanY=(MapWorldHeight/2f-centerY)*scale;
            mapSurface.Invalidate();
        }
        float MapScale()
        {
            if(mapAction==MapAction.ResizeFloor)return mapFloorResizeStartScale;
            var client=mapSurface.ClientSize;
            return Math.Max(0.01f,Math.Min((client.Width-24f)/MapWorldWidth,
                (client.Height-24f)/MapWorldHeight))*mapZoom;
        }
        PointF MapToScreen(PointF point)
        {
            float scale=MapScale();
            if(mapAction==MapAction.ResizeFloor)
                return new PointF(mapFloorResizeStartOrigin.X+point.X*scale,
                    mapFloorResizeStartOrigin.Y+point.Y*scale);
            return new PointF((mapSurface.ClientSize.Width-MapWorldWidth*scale)/2+mapPanX+point.X*scale,
                (mapSurface.ClientSize.Height-MapWorldHeight*scale)/2+mapPanY+point.Y*scale);
        }
        PointF ScreenToMap(Point point)
        {
            float scale=MapScale();
            if(mapAction==MapAction.ResizeFloor)
                return new PointF((point.X-mapFloorResizeStartOrigin.X)/scale,
                    (point.Y-mapFloorResizeStartOrigin.Y)/scale);
            return new PointF((point.X-(mapSurface.ClientSize.Width-MapWorldWidth*scale)/2-mapPanX)/scale,
                (point.Y-(mapSurface.ClientSize.Height-MapWorldHeight*scale)/2-mapPanY)/scale);
        }
        static float Clamp(float n,float lower,float upper){return Math.Max(lower,Math.Min(upper,n));}
        PointF ClampMapPoint(PointF p){return new PointF(Clamp(p.X,10,MapWorldWidth-10),Clamp(p.Y,10,MapWorldHeight-10));}
        RectangleF ScreenRoomRect(MapRoomData room)
        {
            var p=MapToScreen(new PointF(room.X,room.Y));float scale=MapScale();
            return new RectangleF(p.X,p.Y,room.Width*scale,room.Height*scale);
        }
        MapRoomData MapRoomAt(PointF p)
        {
            return CurrentMapFloor.Rooms.LastOrDefault(r=>new RectangleF(r.X,r.Y,r.Width,r.Height).Contains(p));
        }
        MapPcData MapPcAt(PointF p)
        {
            float tolerance=15f/MapScale();
            return mapData.Computers.Where(pc=>pc.FloorId==mapData.CurrentFloorId)
                .LastOrDefault(pc=>Math.Abs(pc.X-p.X)<=tolerance&&Math.Abs(pc.Y-p.Y)<=tolerance);
        }
        int GetResizeMask(MapRoomData room,PointF point)
        {
            float t=9f/MapScale();
            bool inX=point.X>=room.X-t&&point.X<=room.X+room.Width+t;
            bool inY=point.Y>=room.Y-t&&point.Y<=room.Y+room.Height+t;
            if(!inX||!inY)return 0;
            int mask=0;
            if(Math.Abs(point.X-room.X)<=t)mask|=1;
            else if(Math.Abs(point.X-room.X-room.Width)<=t)mask|=2;
            if(Math.Abs(point.Y-room.Y)<=t)mask|=4;
            else if(Math.Abs(point.Y-room.Y-room.Height)<=t)mask|=8;
            return mask;
        }
        int GetFloorResizeMask(PointF point)
        {
            float t=10f/MapScale();
            bool nearRight=Math.Abs(point.X-MapWorldWidth)<=t &&point.Y>=-t&&point.Y<=MapWorldHeight+t;
            bool nearBottom=Math.Abs(point.Y-MapWorldHeight)<=t&&point.X>=-t&&point.X<=MapWorldWidth+t;
            return (nearRight?2:0)|(nearBottom?8:0);
        }
        void MapMouseDown(object sender,MouseEventArgs e)
        {
            HideMapScreenPreview();
            mapSurface.Focus();
            mapScreenStart=e.Location;
            mapPointerStart=ScreenToMap(e.Location);
            mapChanged=false;mapAction=MapAction.None;mapGestureSnapshot=null;
            if(e.Button==MouseButtons.Right||e.Button==MouseButtons.Middle||
                (e.Button==MouseButtons.Left&&mapSpaceHeld))
            {
                mapAction=MapAction.Pan;mapSurface.Cursor=Cursors.SizeAll;return;
            }
            if(e.Button!=MouseButtons.Left)return;
            PointF point=ClampMapPoint(mapPointerStart);
            if(mapEditEnabled&&!string.IsNullOrEmpty(mapPendingObjectKind))
            {
                var before=CaptureMapState();float w=mapPendingObjectKind=="wall"?120:mapPendingObjectKind=="door"||mapPendingObjectKind=="window"?80:mapPendingObjectKind=="chair"||mapPendingObjectKind=="projector"?28:mapPendingObjectKind=="text"?100:65;
                float h=mapPendingObjectKind=="wall"?12:mapPendingObjectKind=="door"||mapPendingObjectKind=="window"?14:mapPendingObjectKind=="chair"||mapPendingObjectKind=="projector"?28:mapPendingObjectKind=="text"?28:48;
                if(IsMapSnapping()){point.X=SnapMapAxis(point.X,0,MapWorldWidth,mapData.GridSpacing);point.Y=SnapMapAxis(point.Y,0,MapWorldHeight,mapData.GridSpacing);}
                var obj=new MapObjectData{Id=mapNextObjectId++,FloorId=mapData.CurrentFloorId,Kind=mapPendingObjectKind,Name=MapObjectName(mapPendingObjectKind),X=Clamp(point.X-w/2,0,MapWorldWidth-w),Y=Clamp(point.Y-h/2,0,MapWorldHeight-h),Width=w,Height=h};
                mapData.Objects.Add(obj);mapSelectedObjectId=obj.Id;mapPendingObjectKind=null;CommitMapEdit(before);SaveSchoolMap();mapSurface.Cursor=Cursors.Default;mapHint.Text="Objeto adicionado. Clique e arraste para reposicionar; use Excluir objeto para removê-lo.";mapSurface.Invalidate();return;
            }
            if(mapEditEnabled&&!string.IsNullOrEmpty(mapPendingIp))
            {
                string before=CaptureMapState();
                var current=mapData.Computers.FirstOrDefault(p=>p.IP==mapPendingIp);
                if(current==null)
                {
                    PcInfo mappedPc;string mappedId=devices.TryGetValue(mapPendingIp,out mappedPc)?mappedPc.ClientId:null;
                    current=new MapPcData{IP=mapPendingIp,ClientId=mappedId,LabelMode=mapPendingLabelMode};
                    mapData.Computers.Add(current);
                }
                PointF snapped=SnapMapPcPoint(point);
                current.FloorId=mapData.CurrentFloorId;current.X=snapped.X;current.Y=snapped.Y;
                selectedIps.Clear();selectedIps.Add(current.IP);mapFocusedIp=current.IP;
                mapSelectedRoomId=-1;mapPendingIp=null;mapPendingLabelMode="pc";mapMovingOne=false;
                CommitMapEdit(before);SaveSchoolMap();UpdateMapUi();RenderSelection();
                mapHint.Text="PC posicionado. Selecione Mover PC para alterar sua posição.";
                mapSurface.Cursor=Cursors.Default;return;
            }
            // A borda direita, inferior e o canto da planta ajustam o tamanho do andar.
            // Shift continua reservado para a seleção múltipla, mesmo perto das bordas.
            if(mapEditEnabled&&(ModifierKeys&Keys.Shift)!=Keys.Shift)
            {
                mapFloorResizeMask=GetFloorResizeMask(mapPointerStart);
                if(mapFloorResizeMask!=0)
                {
                    var floor=CurrentMapFloor;
                    mapFloorOriginal=new SizeF(floor.Width,floor.Height);
                    mapFloorResizeStartScale=MapScale();
                    mapFloorResizeStartOrigin=MapToScreen(new PointF(0,0));
                    mapInitialFloorRooms=floor.Rooms.ToDictionary(r=>r.Id,
                        r=>new RectangleF(r.X,r.Y,r.Width,r.Height));
                    mapInitialFloorPcs=mapData.Computers.Where(p=>p.FloorId==floor.Id)
                        .ToDictionary(p=>p.IP,p=>new PointF(p.X,p.Y));
                    mapGestureSnapshot=CaptureMapState();
                    mapAction=MapAction.ResizeFloor;
                    mapSurface.Cursor=mapFloorResizeMask==10?Cursors.SizeNWSE:
                        mapFloorResizeMask==2?Cursors.SizeWE:Cursors.SizeNS;
                    return;
                }
            }
            if(mapPointerStart.X<0||mapPointerStart.Y<0||
                mapPointerStart.X>MapWorldWidth||mapPointerStart.Y>MapWorldHeight)return;
            var pc=MapPcAt(point)??MapPcAtLabel(e.Location);
            if(pc!=null)
            {
                bool wasSelected=selectedIps.Contains(pc.IP);
                bool additive=(ModifierKeys&Keys.Control)==Keys.Control;
                if(additive){if(wasSelected)selectedIps.Remove(pc.IP);else selectedIps.Add(pc.IP);}
                else if(!wasSelected||selectedIps.Count<=1){selectedIps.Clear();selectedIps.Add(pc.IP);}
                mapFocusedIp=selectedIps.Contains(pc.IP)?pc.IP:null;mapSelectedRoomId=-1;
                mapInitialPcPositions=mapData.Computers.Where(p=>p.FloorId==mapData.CurrentFloorId&&selectedIps.Contains(p.IP))
                    .ToDictionary(p=>p.IP,p=>new PointF(p.X,p.Y));
                // O PC clicado é a referência de encaixe. Ao mover um conjunto,
                // cada PC preserva a distância original em relação aos demais.
                mapDragAnchorIp=pc.IP;
                if(mapEditEnabled&&mapInitialPcPositions.Count>=1&&selectedIps.Contains(pc.IP)&&!additive)
                {mapGestureSnapshot=CaptureMapState();mapAction=MapAction.DragGroup;}
                UpdateMapDetails();RenderSelection();mapSurface.Invalidate();return;
            }
            var hitObject=mapData.Objects==null?null:mapData.Objects.Where(o=>o.FloorId==mapData.CurrentFloorId).LastOrDefault(o=>new RectangleF(o.X,o.Y,o.Width,o.Height).Contains(point));
            if(hitObject!=null)
            {
                mapSelectedObjectId=hitObject.Id;mapSelectedRoomId=-1;mapFocusedIp=null;
                if(mapEditEnabled){mapObjectOriginal=new PointF(hitObject.X,hitObject.Y);mapGestureSnapshot=CaptureMapState();mapAction=MapAction.DragObject;}
                mapSurface.Invalidate();return;
            }
            mapSelectedObjectId=-1;
            // Shift + arrastar força seleção por área, mesmo dentro das salas.
            if((ModifierKeys&Keys.Shift)==Keys.Shift)
            {
                mapSelectedRoomId=-1;mapFocusedIp=null;
                mapSelectionAdditive=(ModifierKeys&Keys.Control)==Keys.Control;
                if(!mapSelectionAdditive)selectedIps.Clear();
                mapSelectionRect=new RectangleF(point.X,point.Y,0,0);
                mapAction=MapAction.Selection;
                UpdateMapDetails();RenderSelection();mapSurface.Invalidate();return;
            }
            var room=CurrentMapFloor.Rooms.LastOrDefault(r=>GetResizeMask(r,point)!=0||
                new RectangleF(r.X,r.Y,r.Width,r.Height).Contains(point));
            if(room!=null)
            {
                mapSelectedRoomId=room.Id;mapFocusedIp=null;
                mapResizeMask=GetResizeMask(room,point);
                mapRoomOriginal=new RectangleF(room.X,room.Y,room.Width,room.Height);
                mapInitialPcPositions=mapData.Computers.Where(p=>p.FloorId==mapData.CurrentFloorId&&
                    mapRoomOriginal.Contains(new PointF(p.X,p.Y)))
                    .ToDictionary(p=>p.IP,p=>new PointF(p.X,p.Y));
                if(mapEditEnabled)
                {
                    mapGestureSnapshot=CaptureMapState();
                    mapAction=mapResizeMask==0?MapAction.DragRoom:MapAction.ResizeRoom;
                }
                UpdateMapDetails();mapSurface.Invalidate();return;
            }
            mapSelectedRoomId=-1;mapFocusedIp=null;
            mapSelectionAdditive=(ModifierKeys&Keys.Control)==Keys.Control;
            if(!mapSelectionAdditive)selectedIps.Clear();
            mapSelectionRect=new RectangleF(point.X,point.Y,0,0);
            mapAction=MapAction.Selection;UpdateMapDetails();RenderSelection();mapSurface.Invalidate();
        }
        void MapMouseMove(object sender,MouseEventArgs e)
        {
            if(mapAction==MapAction.None)
            {
                UpdateMapPcTooltip(e);
                UpdateMapScreenPreview(e);
                if(!mapEditEnabled)
                {
                    var hoverPoint=ScreenToMap(e.Location);
                    mapSurface.Cursor=MapPcAt(hoverPoint)!=null||MapPcAtLabel(e.Location)!=null?
                        Cursors.Hand:Cursors.Default;
                    return;
                }
                if(!string.IsNullOrEmpty(mapPendingIp)){mapSurface.Cursor=Cursors.Cross;return;}
                PointF hover=ScreenToMap(e.Location);
                int edge=GetFloorResizeMask(hover);
                if(edge!=0&&(ModifierKeys&Keys.Shift)!=Keys.Shift)
                {
                    mapSurface.Cursor=edge==10?Cursors.SizeNWSE:
                        edge==2?Cursors.SizeWE:Cursors.SizeNS;
                    return;
                }
                var room=CurrentMapFloor.Rooms.LastOrDefault(r=>GetResizeMask(r,hover)!=0);
                mapSurface.Cursor=MapPcAt(hover)!=null||MapPcAtLabel(e.Location)!=null?Cursors.Hand:
                    room!=null?Cursors.SizeNWSE:Cursors.Default;return;
            }
            PointF point=ScreenToMap(e.Location);
            float dx=point.X-mapPointerStart.X,dy=point.Y-mapPointerStart.Y;
            if(mapAction==MapAction.Pan)
            {
                mapPanX+=e.X-mapScreenStart.X;mapPanY+=e.Y-mapScreenStart.Y;
                mapScreenStart=e.Location;mapSurface.Invalidate();return;
            }
            if((e.Button&MouseButtons.Left)==0)return;
            if(mapAction==MapAction.ResizeFloor)
            {
                float pixelDx=(e.X-mapScreenStart.X)/mapFloorResizeStartScale;
                float pixelDy=(e.Y-mapScreenStart.Y)/mapFloorResizeStartScale;
                var minSize=MinimumFloorSizeForContents(CurrentMapFloor);
                float width=(mapFloorResizeMask&2)!=0?
                    Clamp(mapFloorOriginal.Width+pixelDx,
                        Math.Max(MapMinWidth,minSize.Width),MapMaxWidth):mapFloorOriginal.Width;
                float height=(mapFloorResizeMask&8)!=0?
                    Clamp(mapFloorOriginal.Height+pixelDy,
                        Math.Max(MapMinHeight,minSize.Height),MapMaxHeight):mapFloorOriginal.Height;
                // Arrastar a borda cria/remove espaço livre, sem alterar as salas.
                ResizeMapFloorContents(CurrentMapFloor,width,height,mapFloorOriginal.Width,
                    mapFloorOriginal.Height,mapInitialFloorRooms,mapInitialFloorPcs,false);
                mapChanged=Math.Abs(width-mapFloorOriginal.Width)>0.01f||
                    Math.Abs(height-mapFloorOriginal.Height)>0.01f;
                return;
            }
            if(mapAction==MapAction.Selection)
            {
                mapSelectionRect=RectangleF.FromLTRB(Math.Min(mapPointerStart.X,point.X),
                    Math.Min(mapPointerStart.Y,point.Y),Math.Max(mapPointerStart.X,point.X),
                    Math.Max(mapPointerStart.Y,point.Y));
                mapSurface.Invalidate();return;
            }
            if(mapAction==MapAction.DragObject)
            {
                var obj=mapData.Objects.FirstOrDefault(o=>o.Id==mapSelectedObjectId);if(obj==null)return;
                PointF target=new PointF(mapObjectOriginal.X+dx,mapObjectOriginal.Y+dy);
                if(IsMapSnapping()){target.X=SnapMapAxis(target.X,0,MapWorldWidth-obj.Width,mapData.GridSpacing);target.Y=SnapMapAxis(target.Y,0,MapWorldHeight-obj.Height,mapData.GridSpacing);}
                obj.X=Clamp(target.X,0,MapWorldWidth-obj.Width);obj.Y=Clamp(target.Y,0,MapWorldHeight-obj.Height);
                mapChanged=Math.Abs(dx)>0.001f||Math.Abs(dy)>0.001f;mapSurface.Invalidate();return;
            }
            if(mapAction==MapAction.DragGroup)
            {
                if(mapInitialPcPositions.Count==0)return;
                float minX=mapInitialPcPositions.Values.Min(p=>p.X);
                float maxX=mapInitialPcPositions.Values.Max(p=>p.X);
                float minY=mapInitialPcPositions.Values.Min(p=>p.Y);
                float maxY=mapInitialPcPositions.Values.Max(p=>p.Y);
                PointF anchor;
                if(mapDragAnchorIp==null||!mapInitialPcPositions.TryGetValue(mapDragAnchorIp,out anchor))
                    anchor=mapInitialPcPositions.First().Value;
                // Restringe o movimento do grupo inteiro antes de aplicar o encaixe.
                // Nenhum PC muda sua posição relativa ao bater na borda do andar.
                float lowerX=anchor.X+10-minX,upperX=anchor.X+MapWorldWidth-10-maxX;
                float lowerY=anchor.Y+10-minY,upperY=anchor.Y+MapWorldHeight-10-maxY;
                float targetX=Clamp(anchor.X+dx,lowerX,upperX);
                float targetY=Clamp(anchor.Y+dy,lowerY,upperY);
                if(IsMapSnapping())
                {
                    targetX=SnapMapAxis(targetX,lowerX,upperX,mapData.GridSpacing);
                    targetY=SnapMapAxis(targetY,lowerY,upperY,mapData.GridSpacing);
                }
                float deltaX=targetX-anchor.X,deltaY=targetY-anchor.Y;
                foreach(var entry in mapInitialPcPositions)
                {
                    var placement=mapData.Computers.FirstOrDefault(p=>p.IP==entry.Key);
                    if(placement==null)continue;
                    placement.X=entry.Value.X+deltaX;
                    placement.Y=entry.Value.Y+deltaY;
                }
                mapChanged=Math.Abs(deltaX)>0.001f||Math.Abs(deltaY)>0.001f;
                mapSurface.Invalidate();return;
            }
            MapRoomData roomMoving=SelectedMapRoom();if(roomMoving==null)return;
            if(mapAction==MapAction.DragRoom)
            {
                roomMoving.X=Clamp(mapRoomOriginal.X+dx,3,MapWorldWidth-roomMoving.Width-3);
                roomMoving.Y=Clamp(mapRoomOriginal.Y+dy,3,MapWorldHeight-roomMoving.Height-3);
                float effectiveX=roomMoving.X-mapRoomOriginal.X,effectiveY=roomMoving.Y-mapRoomOriginal.Y;
                // Ao deslocar a sala, os PCs que estavam dentro acompanham o espaço.
                foreach(var entry in mapInitialPcPositions)
                {
                    var pc=mapData.Computers.FirstOrDefault(p=>p.IP==entry.Key);
                    if(pc!=null){pc.X=Clamp(entry.Value.X+effectiveX,10,MapWorldWidth-10);
                        pc.Y=Clamp(entry.Value.Y+effectiveY,10,MapWorldHeight-10);}
                }
            }
            else if(mapAction==MapAction.ResizeRoom)
            {
                float left=mapRoomOriginal.Left,top=mapRoomOriginal.Top,
                    right=mapRoomOriginal.Right,bottom=mapRoomOriginal.Bottom;
                if((mapResizeMask&1)!=0)left=Clamp(left+dx,3,right-65);
                if((mapResizeMask&2)!=0)right=Clamp(right+dx,left+65,MapWorldWidth-3);
                if((mapResizeMask&4)!=0)top=Clamp(top+dy,3,bottom-52);
                if((mapResizeMask&8)!=0)bottom=Clamp(bottom+dy,top+52,MapWorldHeight-3);
                roomMoving.X=left;roomMoving.Y=top;roomMoving.Width=right-left;roomMoving.Height=bottom-top;
            }
            mapChanged=true;mapSurface.Invalidate();
        }
        void MapMouseUp(object sender,MouseEventArgs e)
        {
            if(mapAction==MapAction.Selection)
            {
                float span=Math.Abs(mapPointerStart.X-ScreenToMap(e.Location).X)+
                    Math.Abs(mapPointerStart.Y-ScreenToMap(e.Location).Y);
                if(span>6)
                {
                    var inside=mapData.Computers.Where(p=>p.FloorId==mapData.CurrentFloorId&&
                        mapSelectionRect.Contains(new PointF(p.X,p.Y))).ToArray();
                    foreach(var p in inside)selectedIps.Add(p.IP);
                    mapFocusedIp=inside.Length==1?inside[0].IP:null;
                }
                RenderSelection();UpdateMapDetails();
            }
            else if(mapChanged&&(mapAction==MapAction.DragRoom||mapAction==MapAction.ResizeRoom||
                mapAction==MapAction.ResizeFloor||mapAction==MapAction.DragGroup||mapAction==MapAction.DragObject))
            {
                CommitMapEdit(mapGestureSnapshot);
                SaveSchoolMap();UpdateMapDetails();UpdateMapUi();
            }
            mapAction=MapAction.None;mapFloorResizeMask=0;mapSelectionRect=RectangleF.Empty;
            mapGestureSnapshot=null;mapDragAnchorIp=null;
            mapSurface.Cursor=Cursors.Default;mapSurface.Invalidate();
        }
        static bool MapLabelFits(Rectangle label,Rectangle area,List<Rectangle> reserved)
        {
            if(!area.Contains(label))return false;
            var padded=Rectangle.Inflate(label,3,2);
            return !reserved.Any(other=>padded.IntersectsWith(other));
        }
        Rectangle FindMapLabel(PointF anchor,int width,int height,Rectangle area,List<Rectangle> reserved)
        {
            // Primeiro tenta manter o nome logo abaixo do PC. Se houver colisão,
            // procura posições acima, abaixo e nas laterais, ordenadas por proximidade.
            // Todas as medidas são em pixels: o layout se recalcula ao mudar zoom.
            int midX=(int)Math.Round(anchor.X);
            int midY=(int)Math.Round(anchor.Y);
            var spots=new List<Point>();
            for(int k=0;k<=9;k++)
            {
                int down=16+k*(height+4);
                int up=-height-16-k*(height+4);
                foreach(int shift in new[]{0,-28,28,-58,58,-92,92,-145,145})
                {
                    spots.Add(new Point(midX-width/2+shift,midY+down));
                    spots.Add(new Point(midX-width/2+shift,midY+up));
                }
            }
            spots.Add(new Point(midX+18,midY-height/2));
            spots.Add(new Point(midX-width-18,midY-height/2));
            foreach(var pt in spots)
            {
                var box=new Rectangle(pt.X,pt.Y,width,height);
                if(MapLabelFits(box,area,reserved))return box;
            }
            // Modo de alta densidade: procurar qualquer espaço ainda livre no mapa.
            // Isso impede que dois nomes sejam desenhados no mesmo lugar.
            Rectangle best=Rectangle.Empty;
            double score=double.MaxValue;
            for(int y=area.Top;y+height<=area.Bottom;y+=height+5)
            {
                for(int x=area.Left;x+width<=area.Right;x+=Math.Max(12,width/3))
                {
                    var box=new Rectangle(x,y,width,height);
                    if(!MapLabelFits(box,area,reserved))continue;
                    double dx=(x+width/2)-anchor.X,dy=(y+height/2)-anchor.Y;
                    double distance=dx*dx+dy*dy;
                    if(distance<score){score=distance;best=box;}
                }
            }
            return best;
        }
        void LayoutMapPcLabels(List<MapPcLabel> items,Font font,RectangleF floorBounds)
        {
            var area=Rectangle.Intersect(mapSurface.ClientRectangle,Rectangle.Ceiling(floorBounds));
            area.Inflate(-6,-6);
            if(area.Width<44||area.Height<20)return;
            var reserved=new List<Rectangle>();
            foreach(var item in items)
            {
                reserved.Add(new Rectangle((int)item.Anchor.X-14,(int)item.Anchor.Y-14,28,28));
            }
            // Evita que os nomes dos PCs cubram também os títulos das salas.
            foreach(var room in CurrentMapFloor.Rooms)
            {
                RectangleF r=ScreenRoomRect(room);
                reserved.Add(new Rectangle((int)r.X+6,(int)r.Y+6,
                    Math.Max(0,Math.Min(180,(int)r.Width-12)),22));
            }
            foreach(var item in items.OrderBy(i=>i.Anchor.Y).ThenBy(i=>i.Anchor.X).ThenBy(i=>i.IP))
            {
                var measured=TextRenderer.MeasureText(item.Name,font,new Size(1400,26),
                    TextFormatFlags.NoPrefix|TextFormatFlags.SingleLine);
                int idealWidth=Math.Max(45,Math.Min(125,measured.Width+10));
                // Com a planta lotada, reduzir o rótulo é preferível a encavalar nomes.
                foreach(int width in new[]{idealWidth,Math.Min(idealWidth,95),Math.Min(idealWidth,68)})
                {
                    if(width>area.Width)continue;
                    var found=FindMapLabel(item.Anchor,width,19,area,reserved);
                    if(found==Rectangle.Empty)continue;
                    item.Bounds=found;
                    reserved.Add(Rectangle.Inflate(found,3,2));
                    break;
                }
                // Em um zoom muito distante pode não haver espaço físico suficiente;
                // nesse caso a identificação continua acessível ao clicar no ícone.
            }
        }
        void DrawSchoolMap(object sender,PaintEventArgs e)
        {
            var g=e.Graphics;g.Clear(Palette.Background);g.SmoothingMode=SmoothingMode.AntiAlias;
            if(CurrentMapFloor==null){mapDisplayedLabels.Clear();return;}
            float scale=MapScale();PointF origin=MapToScreen(new PointF(0,0));
            RectangleF bounds=new RectangleF(origin.X,origin.Y,MapWorldWidth*scale,MapWorldHeight*scale);
            using(var brush=new SolidBrush(Palette.Sidebar))g.FillRectangle(brush,bounds);
            var clipped=g.Save();g.SetClip(bounds);
            // Grade opcional em unidades do mapa. Em zoom distante desenha linhas
            // mais espaçadas (múltiplos exatos), sem sobrecarregar o desenho.
            if(mapData.ShowGrid==true)
            {
                int unit=mapData.GridSpacing>0?mapData.GridSpacing:20;
                int step=unit*Math.Max(1,(int)Math.Ceiling(11f/(unit*scale)));
                using(var minor=new Pen(Color.FromArgb(33,49,61),1))
                using(var major=new Pen(Color.FromArgb(45,65,78),1))
                {
                    int i=0;
                    for(float x=0;x<MapWorldWidth;x+=step,i++)
                    {
                        var a=MapToScreen(new PointF(x,0));var b=MapToScreen(new PointF(x,MapWorldHeight));
                        g.DrawLine(i%5==0?major:minor,a,b);
                    }
                    i=0;
                    for(float y=0;y<MapWorldHeight;y+=step,i++)
                    {
                        var a=MapToScreen(new PointF(0,y));var b=MapToScreen(new PointF(MapWorldWidth,y));
                        g.DrawLine(i%5==0?major:minor,a,b);
                    }
                }
            }
            foreach(var room in CurrentMapFloor.Rooms)
            {
                bool chosen=room.Id==mapSelectedRoomId;
                RectangleF r=ScreenRoomRect(room);
                if(r.Width<=0.01f||r.Height<=0.01f)continue;
                using(var fill=new LinearGradientBrush(r,
                    chosen?Color.FromArgb(38,64,69):Palette.MapRoom,
                    chosen?Color.FromArgb(28,46,51):Color.FromArgb(30,44,55),
                    LinearGradientMode.Vertical))
                using(var line=new Pen(chosen?Palette.Accent:Palette.Border,chosen?1.7f:1.0f))
                {
                    g.FillRectangle(fill,r);
                    g.DrawRectangle(line,r.X,r.Y,r.Width,r.Height);
                    if(r.Width>25&&r.Height>30)
                    {
                        using(var accent=new Pen(chosen?Palette.Accent:Color.FromArgb(57,81,92),1f))
                            g.DrawLine(accent,r.Left+7,r.Top+29,r.Right-7,r.Top+29);
                    }
                }
                var label=new Rectangle((int)r.X+9,(int)r.Y+8,Math.Max(15,(int)r.Width-18),21);
                using(var labelFont=new Font("Segoe UI Semibold",9,FontStyle.Regular))
                    TextRenderer.DrawText(g,room.Name,labelFont,label,
                        chosen?Palette.Text:Palette.Muted,TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
                if(chosen&&mapEditEnabled)
                {
                    foreach(var v in new[]{new PointF(r.Left,r.Top),new PointF(r.Right,r.Top),
                        new PointF(r.Left,r.Bottom),new PointF(r.Right,r.Bottom),
                        new PointF((r.Left+r.Right)/2,r.Top),new PointF((r.Left+r.Right)/2,r.Bottom),
                        new PointF(r.Left,(r.Top+r.Bottom)/2),new PointF(r.Right,(r.Top+r.Bottom)/2)})
                    {
                        using(var b=new SolidBrush(Palette.Accent))g.FillRectangle(b,v.X-4,v.Y-4,8,8);
                    }
                }
            }
            DrawMapObjects(g);
            mapDisplayedLabels.Clear();
            var visible=new List<MapPcLabel>();
            foreach(var place in mapData.Computers.Where(p=>p.FloorId==mapData.CurrentFloorId))
            {
                PcInfo pc=ResolveMapPc(place);if(pc==null)continue;
                place.IP=pc.IP;if(!string.IsNullOrWhiteSpace(pc.ClientId))place.ClientId=pc.ClientId;
                var pt=MapToScreen(new PointF(place.X,place.Y));
                // Os rótulos e os ícones são desenhados em passagens separadas.
                // Assim os nomes podem ser deslocados sem alterar as posições dos PCs.
                visible.Add(new MapPcLabel{IP=pc.IP,ClientId=pc.ClientId,Name=GetMapPcLabel(place,pc),Anchor=pt,
                    Selected=selectedIps.Contains(pc.IP)});
                const float radius=11f;
                using(var b=new SolidBrush(pc.Online?Palette.Green:Palette.Muted))
                using(var stroke=new Pen(selectedIps.Contains(place.IP)?Palette.Accent:Palette.Border,
                    selectedIps.Contains(place.IP)?2.5f:1.2f))
                {
                    g.FillEllipse(b,pt.X-radius,pt.Y-radius,radius*2,radius*2);
                    g.DrawEllipse(stroke,pt.X-radius-2,pt.Y-radius-2,radius*2+4,radius*2+4);
                }
                GraphicsUi.Icon(g,"computer",new Rectangle((int)pt.X-8,(int)pt.Y-8,16,16),Palette.Background);
            }
            using(var font=new Font("Segoe UI Semibold",8,FontStyle.Regular))
            {
                LayoutMapPcLabels(visible,font,bounds);
                // Linhas de ligação são desenhadas antes do texto, preservando legibilidade.
                foreach(var label in visible.Where(item=>!item.Bounds.IsEmpty))
                {
                    var rectangle=label.Bounds;
                    float endX=Clamp(label.Anchor.X,rectangle.Left,rectangle.Right);
                    float endY=Clamp(label.Anchor.Y,rectangle.Top,rectangle.Bottom);
                    float dx=endX-label.Anchor.X,dy=endY-label.Anchor.Y;
                    float length=(float)Math.Sqrt(dx*dx+dy*dy);
                    if(length>0.01f)
                    {
                        float trim=Math.Min(11f,length);
                        var from=new PointF(label.Anchor.X+dx/length*trim,
                            label.Anchor.Y+dy/length*trim);
                        using(var line=new Pen(label.Selected?Palette.Accent:Color.FromArgb(112, 155, 170, 182),1.2f))
                            g.DrawLine(line,from,new PointF(endX,endY));
                    }
                }
                foreach(var label in visible.Where(item=>!item.Bounds.IsEmpty))
                {
                    using(var rect=GraphicsUi.Round(label.Bounds,4))
                    using(var fill=new SolidBrush(Color.FromArgb(238, 23, 32, 42)))
                    using(var border=new Pen(label.Selected?Palette.Accent:Palette.Border,0.8f))
                    {g.FillPath(fill,rect);g.DrawPath(border,rect);}
                    TextRenderer.DrawText(g,label.Name,font,label.Bounds,Palette.Text,
                        TextFormatFlags.VerticalCenter|TextFormatFlags.HorizontalCenter|
                        TextFormatFlags.EndEllipsis|TextFormatFlags.SingleLine|TextFormatFlags.NoPrefix);
                }
            }
            mapDisplayedLabels.AddRange(visible.Where(label=>!label.Bounds.IsEmpty));
            if(mapAction==MapAction.Selection&&!mapSelectionRect.IsEmpty)
            {
                var a=MapToScreen(new PointF(mapSelectionRect.Left,mapSelectionRect.Top));
                var b=MapToScreen(new PointF(mapSelectionRect.Right,mapSelectionRect.Bottom));
                var rectangle=RectangleF.FromLTRB(a.X,a.Y,b.X,b.Y);
                using(var fill=new SolidBrush(Color.FromArgb(36, 78, 199, 184)))g.FillRectangle(fill,rectangle);
                using(var pen=new Pen(Palette.Accent,1.5f){DashStyle=DashStyle.Dash})
                    g.DrawRectangle(pen,rectangle.X,rectangle.Y,rectangle.Width,rectangle.Height);
            }
            g.Restore(clipped);
            using(var pen=new Pen(Palette.Border,1.35f))
                g.DrawRectangle(pen,bounds.X,bounds.Y,bounds.Width,bounds.Height);
            // Alças visíveis no limite do piso; não dependem da seleção de uma sala.
            if(mapEditEnabled)foreach(var handle in new[]{new PointF(bounds.Right,bounds.Top+bounds.Height/2),
                new PointF(bounds.Left+bounds.Width/2,bounds.Bottom),
                new PointF(bounds.Right,bounds.Bottom)})
            {
                using(var brush=new SolidBrush(Palette.Accent))
                    g.FillRectangle(brush,handle.X-5,handle.Y-5,10,10);
                using(var outline=new Pen(Palette.Background,1.2f))
                    g.DrawRectangle(outline,handle.X-5,handle.Y-5,10,10);
            }
            if(CurrentMapFloor.Rooms.Count==0&&
                !mapData.Computers.Any(p=>p.FloorId==mapData.CurrentFloorId))
            {
                using(var emptyFont=new Font("Segoe UI",10))
                    TextRenderer.DrawText(g,mapEditEnabled?
                        "Mapa vazio — use '+ Sala' para desenhar o andar e '+ PC' para posicionar computadores":
                        "Mapa vazio — habilite edição para criar salas e posicionar computadores",
                        emptyFont,mapSurface.ClientRectangle,Palette.Muted,
                        TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak);
            }
        }
        sealed class HardwareInventoryRow
        {
            public PcInfo Pc;
            public ListViewItem Item;
        }
        string HardwareSummary(string raw,string prefix)
        {
            if(string.IsNullOrWhiteSpace(raw))return "—";
            var lines=raw.Split(new[]{"\r\n","\n"},StringSplitOptions.None);
            int index=Array.FindIndex(lines,x=>x.StartsWith(prefix,StringComparison.OrdinalIgnoreCase));
            if(index<0)return "—";
            if(prefix.Equals("PROCESSADOR",StringComparison.OrdinalIgnoreCase))
                return index+1<lines.Length?lines[index+1].Trim():"—";
            return lines[index].Substring(prefix.Length).Trim(' ',':');
        }
        async void OpenHardwareInventoryDialog()
        {
            var targets=devices.Values.OrderBy(x=>x.DisplayName).ToArray();
            using(var dialog=new Form{Text="Inventário de computadores",Size=new Size(1120,690),
                MinimumSize=new Size(850,520),StartPosition=FormStartPosition.CenterParent,
                BackColor=Palette.Background,ForeColor=Palette.Text,AutoScaleMode=AutoScaleMode.Dpi})
            {
                ModernTitleBar.Attach(dialog);
                var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(14)};
                root.RowStyles.Add(new RowStyle(SizeType.Absolute,48));
                root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                root.RowStyles.Add(new RowStyle(SizeType.Absolute,48));dialog.Controls.Add(root);
                var header=new Panel{Dock=DockStyle.Fill};
                header.Controls.Add(new Label{Text="INVENTÁRIO DE HARDWARE",AutoSize=true,Location=new Point(2,1),
                    Font=new Font("Segoe UI",12f,FontStyle.Bold),ForeColor=Palette.Text});
                var summary=new Label{Text=targets.Length+" computadores cadastrados • resultados armazenados no Master",AutoSize=true,
                    Location=new Point(3,27),ForeColor=Palette.Muted};header.Controls.Add(summary);root.Controls.Add(header,0,0);
                var split=new SplitContainer{Size=new Size(1080,550),Dock=DockStyle.Fill,Orientation=Orientation.Vertical,
                    BackColor=Palette.Background,Panel1MinSize=360,Panel2MinSize=260,SplitterDistance=650};root.Controls.Add(split,0,1);
                var list=new ListView{Dock=DockStyle.Fill,View=View.Details,FullRowSelect=true,GridLines=true,
                    HideSelection=false,BackColor=Palette.Surface,ForeColor=Palette.Text};
                list.Columns.Add("Computador",170);list.Columns.Add("IP",105);list.Columns.Add("Estado",75);
                list.Columns.Add("CPU",180);list.Columns.Add("RAM",75);list.Columns.Add("Última consulta",125);
                split.Panel1.Controls.Add(list);
                var detail=new TextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,
                    WordWrap=true,Font=new Font("Consolas",9.5f),BackColor=Palette.Surface,ForeColor=Palette.Text,
                    BorderStyle=BorderStyle.FixedSingle};split.Panel2.Controls.Add(detail);
                var rows=new Dictionary<string,HardwareInventoryRow>(StringComparer.OrdinalIgnoreCase);
                foreach(var pc in targets)
                {
                    string cached;mapData.HardwareCache.TryGetValue(pc.IP,out cached);
                    string cpu=HardwareSummary(cached,"PROCESSADOR");
                    string ram=HardwareSummary(cached,"Total instalado:");
                    string stamp="—";
                    if(!string.IsNullOrWhiteSpace(cached))
                    {
                        var first=cached.Split(new[]{"\r\n","\n"},StringSplitOptions.None).FirstOrDefault()??"";
                        if(first.StartsWith("Inventário consultado em "))stamp=first.Substring("Inventário consultado em ".Length);
                    }
                    var item=new ListViewItem(new[]{pc.DisplayName,pc.IP,pc.Online?"Online":"Offline",cpu,ram,stamp}){Tag=pc.IP};
                    if(string.IsNullOrWhiteSpace(cached))item.ForeColor=Palette.Muted;
                    list.Items.Add(item);rows[pc.IP]=new HardwareInventoryRow{Pc=pc,Item=item};
                }
                list.SelectedIndexChanged+=(s,e)=>
                {
                    if(list.SelectedItems.Count==0){detail.Clear();return;}
                    string addr=Convert.ToString(list.SelectedItems[0].Tag),cached;
                    detail.Text=mapData.HardwareCache.TryGetValue(addr,out cached)?cached:
                        "Nenhum inventário salvo para este computador.\r\n\r\nUse 'Atualizar inventário' para consultar quando ele estiver online.";
                };
                var footer=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,WrapContents=false};
                var close=MapActionButton("Fechar",(s,e)=>dialog.Close(),105);
                var refresh=MapActionButton("Atualizar inventário",null,180);
                var selected=MapActionButton("Atualizar selecionado",null,180);
                footer.Controls.Add(close);footer.Controls.Add(refresh);footer.Controls.Add(selected);root.Controls.Add(footer,0,2);
                async Task RefreshRows(PcInfo[] batch)
                {
                    string secret=key.Text.Trim();
                    if(secret.Length<20){detail.Text="Configure a chave compartilhada nas Configurações do Master antes de consultar os Clientes.";return;}
                    foreach(var pc in batch)
                    {
                        var row=rows[pc.IP];row.Item.SubItems[2].Text="Consultando...";
                    }
                    for(int offset=0;offset<batch.Length;offset+=4)
                    {
                        var group=batch.Skip(offset).Take(4).ToArray();
                        var tasks=group.Select(pc=>Task.Run(()=>
                        {
                            try
                            {
                                var response=Protocol.Send(pc.IP,Protocol.Make("hardware","",secret));
                                if(response==null||!response.Ok)throw new IOException(response==null?"Sem resposta":response.Message);
                                return new Tuple<PcInfo,string,string>(pc,response.Message,null);
                            }
                            catch(Exception ex){return new Tuple<PcInfo,string,string>(pc,null,ex.Message);}
                        })).ToArray();
                        var results=await Task.WhenAll(tasks);
                        if(dialog.IsDisposed)return;
                        foreach(var result in results)
                        {
                            var pc=result.Item1;var item=rows[pc.IP].Item;
                            if(result.Item2!=null)
                            {
                                string info="Inventário consultado em "+DateTime.Now.ToString("dd/MM/yyyy HH:mm")+"\r\n\r\n"+result.Item2;
                                mapData.HardwareCache[pc.IP]=info;
                                item.SubItems[2].Text="Atualizado";item.SubItems[3].Text=HardwareSummary(info,"PROCESSADOR");
                                item.SubItems[4].Text=HardwareSummary(info,"Total instalado:");
                                item.SubItems[5].Text=DateTime.Now.ToString("dd/MM/yyyy HH:mm");item.ForeColor=Palette.Text;
                            }
                            else
                            {
                                item.SubItems[2].Text="Falha";item.ToolTipText=result.Item3;
                            }
                        }
                        SaveSchoolMap();
                        if(list.SelectedItems.Count>0)
                        {
                            string addr=Convert.ToString(list.SelectedItems[0].Tag),cached;
                            if(mapData.HardwareCache.TryGetValue(addr,out cached))detail.Text=cached;
                        }
                        summary.Text="Consulta em andamento: "+mapData.HardwareCache.Count+" inventários armazenados";
                    }
                }
                refresh.Click+=async(s,e)=>
                {
                    var online=targets.Where(x=>x.Online).ToArray();
                    if(online.Length==0){detail.Text="Nenhum computador está online para consulta.";return;}
                    refresh.Enabled=false;selected.Enabled=false;
                    try{await RefreshRows(online);summary.Text="Concluído • "+online.Length+" computadores online verificados • "+mapData.HardwareCache.Count+" inventários salvos";}
                    finally{if(!dialog.IsDisposed){refresh.Enabled=true;selected.Enabled=true;}}
                };
                selected.Click+=async(s,e)=>
                {
                    if(list.SelectedItems.Count==0){detail.Text="Selecione um computador na lista.";return;}
                    string addr=Convert.ToString(list.SelectedItems[0].Tag);var pc=rows[addr].Pc;
                    if(!pc.Online){detail.Text="Este computador está offline. O último inventário salvo continua disponível.";return;}
                    refresh.Enabled=false;selected.Enabled=false;
                    try{await RefreshRows(new[]{pc});summary.Text="Inventário atualizado: "+pc.DisplayName;}
                    finally{if(!dialog.IsDisposed){refresh.Enabled=true;selected.Enabled=true;}}
                };
                dialog.Shown+=(s,e)=>
                {
                    if(list.Items.Count>0)list.Items[0].Selected=true;
                    detail.Text="Selecione um computador para visualizar o inventário salvo.\r\n\r\nClique em 'Atualizar inventário' para consultar todos os PCs online.";
                };
                dialog.ShowDialog(this);
            }
        }

        async void OpenMapHardware(string address)
        {
            PcInfo pc;if(!devices.TryGetValue(address,out pc))return;
            using(var dialog=new Form{Text="Propriedades — "+pc.DisplayName,Size=new Size(670,510),
                MinimumSize=new Size(500,380),StartPosition=FormStartPosition.CenterParent,
                BackColor=Palette.Background,ForeColor=Palette.Text,AutoScaleMode=AutoScaleMode.Dpi})
            {
                ModernTitleBar.Attach(dialog);
                var layout=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(15)};
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,42));
                layout.RowStyles.Add(new RowStyle(SizeType.Percent,100));
                layout.RowStyles.Add(new RowStyle(SizeType.Absolute,44));
                dialog.Controls.Add(layout);
                layout.Controls.Add(new Label{Text=pc.DisplayName+"   •   "+pc.IP+"   •   "+(pc.Online?"Online":"Offline"),
                    Dock=DockStyle.Fill,Font=new Font("Segoe UI",11f,FontStyle.Bold),ForeColor=Palette.Text},0,0);
                var output=new TextBox{Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,
                    WordWrap=true,Font=new Font("Consolas",10),Dock=DockStyle.Fill,
                    BackColor=Palette.Surface,ForeColor=Palette.Text,BorderStyle=BorderStyle.FixedSingle};
                layout.Controls.Add(output,0,1);
                string cached;
                if(mapData.HardwareCache.TryGetValue(address,out cached))
                    output.Text="Último inventário salvo:\r\n\r\n"+cached;
                else output.Text="Aguardando consulta aos componentes do Cliente...";
                var buttons=new FlowLayoutPanel{Dock=DockStyle.Fill,FlowDirection=FlowDirection.RightToLeft,WrapContents=false};
                var close=MapActionButton("Fechar",(s,e)=>dialog.Close(),110);
                var refresh=MapActionButton("Atualizar hardware",null,156);
                buttons.Controls.Add(close);buttons.Controls.Add(refresh);layout.Controls.Add(buttons,0,2);
                refresh.Click+=async(s,e)=>
                {
                    if(key.Text.Trim().Length<20){output.Text="Configure a chave compartilhada para consultar o Cliente.";return;}
                    refresh.Enabled=false;output.Text="Consultando processador, memória, placa-mãe e discos...";
                    try
                    {
                        string secret=key.Text.Trim();
                        var response=await Task.Run(()=>Protocol.Send(pc.IP,Protocol.Make("hardware","",secret)));
                        if(dialog.IsDisposed)return;
                        if(response==null)throw new IOException("Nenhuma resposta recebida.");
                        if(!response.Ok)throw new IOException(response.Message);
                        var info="Inventário consultado em "+DateTime.Now.ToString("dd/MM/yyyy HH:mm")+"\r\n\r\n"+response.Message;
                        output.Text=info;
                        mapData.HardwareCache[address]=info;SaveSchoolMap();
                    }
                    catch(Exception ex)
                    {
                        if(dialog.IsDisposed)return;
                        string old;
                        output.Text="Não foi possível atualizar o inventário: "+ex.Message+
                            (mapData.HardwareCache.TryGetValue(address,out old)?"\r\n\r\nÚltimo inventário:\r\n"+old:
                            "\r\n\r\nÉ necessário instalar o Cliente compatível com a versão do mapa.");
                    }
                    finally{if(!dialog.IsDisposed)refresh.Enabled=true;}
                };
                dialog.Shown+=(s,e)=>{if(pc.Online)refresh.PerformClick();};
                dialog.ShowDialog(this);
            }
        }
    }
}
