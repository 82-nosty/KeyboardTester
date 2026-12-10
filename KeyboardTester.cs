using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using System.Runtime.InteropServices;
using System.Diagnostics;
using System.Linq;

class Tester : Form {
    class Cap { public int id; public string name; public RectangleF box; }
    readonly List<Cap> caps = new List<Cap>();
    readonly HashSet<int> seen = new HashSet<int>(), down = new HashSet<int>();
    readonly ComboBox layout = new ComboBox();
    readonly Button start = new Button(), reset = new Button();
    readonly ToolStripStatusLabel status = new ToolStripStatusLabel();
    string last = "—";
    float span;
    IntPtr hook;
    delegate IntPtr Callback(int code, IntPtr msg, IntPtr data);
    readonly Callback callback;
    [DllImport("user32.dll", SetLastError=true)] static extern IntPtr SetWindowsHookEx(int type, Callback cb, IntPtr module, uint thread);
    [DllImport("kernel32.dll",CharSet=CharSet.Auto)] static extern IntPtr GetModuleHandle(string name);
    [DllImport("user32.dll")] static extern bool UnhookWindowsHookEx(IntPtr h);
    [DllImport("user32.dll")] static extern IntPtr CallNextHookEx(IntPtr h,int code,IntPtr msg,IntPtr data);
    [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
    static readonly Color checkedFill = Color.FromArgb(206,225,216);
    static readonly Color pressedFill = Color.FromArgb(44,92,72);
    public Tester() {
        callback=Receive;
        Text="키보드 테스터";
        Font=SystemFonts.MessageBoxFont;
        ClientSize=new Size(1000,392);
        MinimumSize=new Size(770,355);
        DoubleBuffered=true;
        ResizeRedraw=true;
        StartPosition=FormStartPosition.CenterScreen;
        layout.DropDownStyle=ComboBoxStyle.DropDownList;
        layout.AccessibleName="키보드 배열";
        layout.SetBounds(12,12,175,26);
        layout.Items.AddRange(new object[]{"풀사이즈 · 104키","텐키리스 · 87키","한국어 풀사이즈 · 106키","한국어 텐키리스 · 89키"});
        start.SetBounds(194,10,92,27);
        reset.SetBounds(290,10,76,27);
        reset.Text="초기화";
        start.UseVisualStyleBackColor=reset.UseVisualStyleBackColor=true;
        StatusStrip bar=new StatusStrip();
        status.Spring=true;
        status.TextAlign=ContentAlignment.MiddleLeft;
        bar.Items.Add(status);
        Controls.AddRange(new Control[]{layout,start,reset,bar});
        layout.SelectedIndexChanged+=delegate { Stop(); Build(); Clear(); }; layout.SelectedIndex=0;
        start.Click+=delegate { if(hook!=IntPtr.Zero) Stop(); else Begin(); };
        reset.Click+=delegate {Clear();};
        Deactivate+=delegate {Stop();};
        FormClosed+=delegate {Stop();};
    }
    void Begin() {
        hook=SetWindowsHookEx(13,callback,GetModuleHandle(null),0);
        if(hook==IntPtr.Zero) MessageBox.Show("키보드 입력을 감지할 수 없습니다. 오류 "+Marshal.GetLastWin32Error());
        RefreshState();
    }
    void Stop() { if(hook!=IntPtr.Zero) UnhookWindowsHookEx(hook); hook=IntPtr.Zero; down.Clear(); RefreshState(); }
    void Clear(){seen.Clear(); down.Clear(); last="—"; RefreshState();}
    void RefreshState(){
        start.Text=hook==IntPtr.Zero?"테스트 시작":"테스트 중지";
        status.Text=(hook==IntPtr.Zero?"대기   |   ":"테스트 중   |   ")+String.Format("확인한 키   {0} / {1}     ·     최근 입력   {2}",caps.Count(c=>seen.Contains(c.id)),caps.Count,last);
        Invalidate();
    }
    static int PhysicalKey(int vk,int sc,int flags,bool dedicated){
        int scan=sc & 255;
        switch(vk){
            case 0xA1: return 54;
            case 0xA3: return 285;
            case 0xA5: return 312;
            case 0x15: case 0x19:
                if(scan==0x38) return 312;
                if(scan==0x1D) return 285;
                if(vk==0x15) return dedicated ? 0x300 : 312;
                return dedicated ? 0x301 : 285;
            case 144: return 69;
            case 19: return 0x245;
            case 44: return 0x137;
        }
        if(scan==0x36) return 54;
        return sc==0 ? 0x400+vk : sc | ((flags&1)<<8);
    }
    IntPtr Receive(int code, IntPtr msg, IntPtr data){
        if(code<0 || GetForegroundWindow()!=Handle) return CallNextHookEx(hook,code,msg,data);
        int vk=Marshal.ReadInt32(data), sc=Marshal.ReadInt32(data,4), flags=Marshal.ReadInt32(data,8);
        int id=PhysicalKey(vk,sc,flags,layout.SelectedIndex>=2);
        if((flags&128)==0){
            seen.Add(id); down.Add(id); Cap c=caps.Find(k=>k.id==id);
            last=id==54?"오른쪽 Shift":id==285?"오른쪽 Ctrl":id==312?"오른쪽 Alt":c!=null?c.name:((Keys)vk).ToString()+"  ["+id.ToString("X")+"]";
        } else down.Remove(id);
        RefreshState(); return new IntPtr(1);
    }
    void Add(float x,float y,int id,string name,float w=1,float h=1){
        caps.Add(new Cap{id=id,name=name,box=new RectangleF(x,y,w,h)});
    }
    void Run(float x,float y,int first,string labels){
        foreach(string s in labels.Split(' ')) Add(x++,y,first++,s);
    }
    void Build(){
        caps.Clear(); bool num=layout.SelectedIndex%2==0, kr=layout.SelectedIndex>=2; span=num?23.25f:18.5f;
        Add(0,0,1,"Esc"); Run(2,0,59,"F1 F2 F3 F4"); Run(6.5f,0,63,"F5 F6 F7 F8");
        Run(11,0,67,"F9 F10"); Run(13,0,87,"F11 F12");
        Add(0,1.5f,41,"~"); Run(1,1.5f,2,"1 2 3 4 5 6 7 8 9 0 - ="); Add(13,1.5f,14,"Backspace",2);
        Add(0,2.5f,15,"Tab",1.5f); Run(1.5f,2.5f,16,"Q W E R T Y U I O P [ ]"); Add(13.5f,2.5f,43,"\\",1.5f);
        Add(0,3.5f,58,"Caps",1.75f); Run(1.75f,3.5f,30,"A S D F G H J K L ; '"); Add(12.75f,3.5f,28,"Enter",2.25f);
        Add(0,4.5f,42,"Shift",2.25f); Run(2.25f,4.5f,44,"Z X C V B N M , . /"); Add(12.25f,4.5f,54,"Shift",2.75f);
        Add(0,5.5f,29,"Ctrl",1.25f); Add(1.25f,5.5f,347,"Win",1.25f); Add(2.5f,5.5f,56,"Alt",1.25f);
        if(kr){Add(3.75f,5.5f,0x301,"한자"); Add(9,5.5f,0x300,"한/영");}
        Add(kr?4.75f:3.75f,5.5f,57,"Space",kr?4.25f:6.25f);
        Add(10,5.5f,312,"Alt",1.25f); Add(11.25f,5.5f,348,"Win",1.25f);
        Add(12.5f,5.5f,349,"Menu",1.25f); Add(13.75f,5.5f,285,"Ctrl",1.25f);
        float x=15.5f; int[] ids={311,70,581,338,327,329,339,335,337,328,331,336,333};
        string[] names="PrtSc ScrLk Pause Ins Home PgUp Del End PgDn ↑ ← ↓ →".Split();
        for(int i=0;i<9;i++) Add(x+i%3,i<3?0:i<6?1.5f:2.5f,ids[i],names[i]);
        Add(x+1,4.5f,328,"↑"); for(int i=10;i<13;i++) Add(x+i-10,5.5f,ids[i],names[i]);
        if(num){x=19.25f; Add(x,1.5f,69,"Num"); Add(x+1,1.5f,309,"/"); Add(x+2,1.5f,55,"*"); Add(x+3,1.5f,74,"-");
        Run(x,2.5f,71,"7 8 9"); Run(x,3.5f,75,"4 5 6"); Run(x,4.5f,79,"1 2 3"); Add(x+3,2.5f,78,"+",1,2);
        Add(x+3,4.5f,284,"Enter",1,2); Add(x,5.5f,82,"0",2); Add(x+2,5.5f,83,".");}
    }
    protected override void OnPaint(PaintEventArgs e){
        base.OnPaint(e);
        if(span<=0) return;
        Graphics g=e.Graphics;
        float availableHeight=ClientSize.Height-104;
        float unit=Math.Min((ClientSize.Width-24)/span,availableHeight/6.5f);
        float left=(ClientSize.Width-span*unit)/2;
        float top=49+(availableHeight-6.5f*unit)/2;
        foreach(Cap c in caps){
            RectangleF b=c.box;
            Rectangle r=Rectangle.Round(new RectangleF(left+b.X*unit,top+b.Y*unit,b.Width*unit-3,b.Height*unit-3));
            bool pressed=down.Contains(c.id);
            Color fill=pressed?pressedFill:seen.Contains(c.id)?checkedFill:SystemColors.Window;
            using(SolidBrush brush=new SolidBrush(fill)) g.FillRectangle(brush,r);
            ControlPaint.DrawBorder(g,r,SystemColors.ControlDark,ButtonBorderStyle.Solid);
            TextRenderer.DrawText(g,c.name,Font,r,pressed?Color.White:SystemColors.WindowText,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.NoPadding|TextFormatFlags.SingleLine);
        }
        int x=ClientSize.Width-214;
        foreach(string label in new[]{"미확인","누름","확인"}){
            Rectangle chip=new Rectangle(x,20,10,10);
            Color color=label=="미확인"?SystemColors.Window:label=="누름"?pressedFill:checkedFill;
            using(SolidBrush brush=new SolidBrush(color)) g.FillRectangle(brush,chip);
            ControlPaint.DrawBorder(g,chip,SystemColors.ControlDark,ButtonBorderStyle.Solid);
            TextRenderer.DrawText(g,label,Font,new Point(x+13,16),SystemColors.ControlText);
            x+=68;
        }
        TextRenderer.DrawText(g,"창을 벗어나면 테스트가 중지됩니다. 장치 단축키는 작동할 수 있습니다.",Font,
            new Point(10,ClientSize.Height-46),SystemColors.GrayText);
    }
    [STAThread] static void Main(){ Application.EnableVisualStyles(); Application.Run(new Tester()); }
}




