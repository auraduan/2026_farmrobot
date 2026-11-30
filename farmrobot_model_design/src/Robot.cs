using System;
using System.IO;
using System.Collections.Generic;
using SolidWorks.Interop.sldworks;

public sealed class Robot
{
    readonly ISldWorks sw;
    readonly IMathUtility math;
    readonly string root, templates;
    readonly Dictionary<string,double> p;
    readonly Dictionary<string,string> paths = new Dictionary<string,string>();
    readonly List<string> documents = new List<string>();
    readonly List<string> notes = new List<string>();
    IModelDoc2 doc;
    IFeature plane;
    IComponent2 anchor;
    string name;

    static readonly double[] Flat = {1,0,0,0,1,0,0,0,1};
    static readonly double[] Side = {1,0,0,0,0,1,0,-1,0};
    static readonly double[] Forward = {0,1,0,0,0,1,1,0,0};
    static readonly double[] Rear = {0,-1,0,0,0,1,-1,0,0};
    static readonly double[] OtherSide = {-1,0,0,0,0,1,0,1,0};
    static readonly double[] Orange = Color(.95,.24,.035);
    static readonly double[] Dark = Color(.088,.102,.12);
    static readonly double[] Rubber = Color(.038,.041,.045);
    static readonly double[] Black = Color(.028,.033,.044);
    static readonly double[] Metal = Color(.55,.62,.69);
    static readonly double[] White = Color(.77,.81,.84);
    static readonly double[] Glass = Color(.045,.13,.24);
    static readonly double[] Green = Color(.16,.75,.45);

    static double M(double mm) { return mm * .001; }
    static double[] Color(double r,double g,double b)
    { return new[]{r,g,b,.48,.78,.25,.36,0.0,0.0}; }

    public Robot(string root, Dictionary<string,double> parameters)
    {
        this.root = root;
        p = parameters;
        templates = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.CommonApplicationData),
            "SOLIDWORKS","SOLIDWORKS 2026","templates");
        var type = Type.GetTypeFromProgID("SldWorks.Application");
        sw = (ISldWorks)Activator.CreateInstance(type);
        sw.Visible = true;
        math = (IMathUtility)sw.GetMathUtility();
        foreach (var folder in new[]{"models/parts","models/assemblies","exports"})
            Directory.CreateDirectory(Path.Combine(root,folder));
    }

    void New(string title, bool assembly = false)
    {
        name = title;
        string folder = assembly ? Path.Combine("models","assemblies") : Path.Combine("models","parts");
        paths[title] = Path.Combine(root,folder,title + (assembly ? ".SLDASM" : ".SLDPRT"));
        // Close the prior generated document before replacing it on a repeat run.
        var existing = (IModelDoc2)sw.GetOpenDocumentByName(paths[title]);
        if (existing != null) sw.CloseDoc(existing.GetTitle());
        doc = (IModelDoc2)sw.NewDocument(Path.Combine(templates,
            assembly ? "gb_assembly.asmdot" : "gb_part.prtdot"),0,0,0);
        if (doc == null) throw new InvalidOperationException("Template: " + title);
        anchor = null;
        if (!assembly)
        {
            for (var f=(IFeature)doc.FirstFeature(); f!=null; f=(IFeature)f.GetNextFeature())
                if (f.GetTypeName2()=="RefPlane") { plane=f; break; }
        }
    }

    void Save()
    {
        doc.ClearSelection2(true);
        doc.ShowNamedView2("*Isometric",7);
        doc.ViewZoomtofit2();
        SaveAs(paths[name]);
        documents.Add(doc.GetTitle());
    }

    void SaveAs(string path)
    {
        int errors=0,warnings=0;
        if (!doc.Extension.SaveAs(path,0,1,null,ref errors,ref warnings))
            throw new InvalidOperationException("Save " + path + " code " + errors);
        if (warnings!=0) notes.Add("Save warning " + warnings + " " + Path.GetFileName(path));
    }

    ISketchManager Sketch { get { return doc.SketchManager; } }

    void Start()
    {
        doc.ClearSelection2(true);
        plane.Select2(false,0);
        Sketch.InsertSketch(true);
        Sketch.AddToDB = true;
        Sketch.DisplayWhenAdded = false;
    }

    void Line(double x1,double y1,double x2,double y2)
    { Sketch.CreateLine(M(x1),M(y1),0,M(x2),M(y2),0); }

    void Poly(params double[] xy)
    {
        for(int i=0;i<xy.Length;i+=2)
        {
            int j=(i+2)%xy.Length;
            Line(xy[i],xy[i+1],xy[j],xy[j+1]);
        }
    }

    void Rect(double x,double y,double width,double height)
    {
        double a=width/2,b=height/2;
        Poly(x-a,y-b,x+a,y-b,x+a,y+b,x-a,y+b);
    }

    void ChamferRect(double w,double h,double c)
    {
        double x=w/2,y=h/2;
        Poly(-x+c,-y,x-c,-y,x,-y+c,x,y-c,x-c,y,-x+c,y,-x,y-c,-x,-y+c);
    }

    void Circle(double x,double y,double radius)
    { Sketch.CreateCircleByRadius(M(x),M(y),0,M(radius)); }

    void Arc(double x,double y,double x1,double y1,double x2,double y2)
    { Sketch.CreateArc(M(x),M(y),0,M(x1),M(y1),0,M(x2),M(y2),0,1); }

    IFeature Finish(string label,double depth,double[] color,bool cut=false,
        int end=6,double start=0,bool reverse=false,bool merge=true)
    {
        var sketch=(IFeature)Sketch.ActiveSketch;
        Sketch.AddToDB=false;
        Sketch.DisplayWhenAdded=true;
        Sketch.InsertSketch(true);
        sketch.Name=label+" Profile";
        sketch.Select2(false,0);
        IFeature feature;
        if (cut)
            feature=doc.FeatureManager.FeatureCut4(true,false,reverse,end,0,M(depth),0,
                false,false,false,false,0,0,false,false,false,false,false,true,true,
                false,false,false,start==0?0:3,M(Math.Abs(start)),start<0,false);
        else
            feature=doc.FeatureManager.FeatureExtrusion3(true,false,reverse,end,0,M(depth),0,
                false,false,false,false,0,0,false,false,false,false,merge,true,true,
                start==0?0:3,M(Math.Abs(start)),start<0);
        if(feature==null) throw new InvalidOperationException(name+" / "+label);
        feature.Name=label;
        if(color!=null)
        {
            var faces=feature.GetFaces() as object[];
            if(faces!=null)
                foreach(IFace2 face in faces) face.MaterialPropertyValues=color;
        }
        return feature;
    }

    void Outline(string title,double w,double h,double c,double depth,double[] color)
    {
        New(title);
        Start();
        ChamferRect(w,h,c);
        Finish("Chamfered Outline",depth,color);
        Save();
    }

    void Disk(string title,double diameter,double depth,double[] color)
    {
        New(title);
        Start();
        Circle(0,0,diameter/2);
        Finish("Round Section",depth,color);
        Save();
    }

    void Slots(int count,double x,double y,double width,double pitch)
    {
        for(int i=0;i<count;i++) Rect(x,y+i*pitch,width,pitch*.39);
    }

    void Capsule(double center,double r)
    {
        Line(-center,-r,center,-r);
        Arc(center,0,center,-r,center,r);
        Line(center,r,-center,r);
        Arc(-center,0,-center,r,-center,-r);
    }

    void Wheel(string title,double diameter,double width,bool drive)
    {
        New(title);
        double r=diameter/2;
        Start(); Circle(0,0,r);
        Finish("Tire",width,Rubber);
        Start(); Circle(0,0,r*.78);
        Finish("Wheel Disc",width+4,Dark);
        Start(); Circle(0,0,r*(drive?.40:.35));
        Finish("Hub",width+10,Metal);
        Start(); Circle(0,0,r*.18);
        Finish("Axle Cap",width+14,Dark);
        Save();
    }

    IComponent2 Add(string part,double x,double y,double z,double[] orientation=null)
    {
        var assembly=(IAssemblyDoc)doc;
        int loadErrors=0, loadWarnings=0;
        if(sw.GetOpenDocumentByName(paths[part])==null)
            sw.OpenDoc6(paths[part], paths[part].EndsWith(".SLDASM")?2:1, 1, "", ref loadErrors, ref loadWarnings);
        var component=(IComponent2)assembly.AddComponent5(paths[part],0,"",false,"",0,0,0);
        if(component==null) throw new InvalidOperationException("Insert "+part+" into "+name);
        var data=new double[16];
        Array.Copy(orientation??Flat,data,9);
        data[9]=M(x); data[10]=M(y); data[11]=M(z); data[12]=1;
        component.Transform2= (MathTransform)math.CreateTransform(data);
        doc.ClearSelection2(true);
        if(anchor==null)
        {
            component.Select4(false,null,false);
            assembly.FixComponent();
            anchor=component;
        }
        else
        {
            var selection=(SelectData)((ISelectionMgr)doc.SelectionManager).CreateSelectData();
            selection.Mark=1;
            anchor.Select4(false,selection,false);
            component.Select4(true,selection,false);
            int error;
            var mate=assembly.AddMate5(16,0,false,0,0,0,0,0,0,0,0,false,false,0,out error);
            if(mate==null)
            {
                notes.Add("Fixed placement fallback "+name+" / "+component.Name2+" mate code "+error);
                doc.ClearSelection2(true);
                component.Select4(false,null,false);
                assembly.FixComponent();
            }
        }
        doc.ClearSelection2(true);
        return component;
    }

    public void Build()
    {
        double tw=p["trackWidth"], t=p["trackThickness"], bw=p["bodyWidth"];
        const double lug=3;
        double r=p["trackHeight"]/2-lug;
        double center=p["trackLength"]/2-r-lug;
        double h=p["bodyHeight"], half=p["bodyLength"]/2, thick=p["chassisThickness"];
        double trackZ=-(r+lug)+thick/2, top=thick/2+h;
        double yTrack=bw/2+tw/2;
        double angle=p["frontAngle"]*Math.PI/180;
        double c=Math.Cos(angle), s=Math.Sin(angle);
        double shoulderZ=h*.43, nose=half, frontTop=nose-(h-shoulderZ)*c/s;
        double screenZ=(h+shoulderZ)/2+thick/2, screenX=(nose+frontTop)/2;
        var screenFrame=new[]{c,0,-s,0,1,0,s,0,c};

        var priorTop=(IModelDoc2)sw.GetOpenDocumentByName(Path.Combine(root,"models","assemblies","TrackedRobot.SLDASM"));
        if(priorTop!=null) sw.CloseDoc(priorTop.GetTitle());
        double deckWidth=p["chassisWidth"];
        New("Chassis");
        Start(); ChamferRect(p["chassisLength"],deckWidth,14);
        Finish("Deck",thick,Dark);
        Save();
        New("Bumper");
        Start(); ChamferRect((p["overallLength"]-p["chassisLength"])/2, bw-14,12);
        Finish("End Guard",8,Dark);
        Save();
        New("TrackMount");
        Start();
        double inboardGap=(bw-deckWidth)/2;
        Poly(0,5,inboardGap,5,inboardGap,-34,inboardGap+9,-34,
            inboardGap+9,-41,0,-41);
        Finish("Stepped Inboard Track Bracket",64,Dark);
        Save();

        New("RubberTrack");
        Start(); Capsule(center,r); Capsule(center,r-t);
        Finish("Continuous Rubber Belt",tw,Rubber);
        Start();
        for(int k=-8;k<=8;k++)
        {
            Rect(k*center/8,r+.5,9,5);
            Rect(k*center/8,-r-.5,9,5);
        }
        for(int side=-1;side<=1;side+=2)
            for(int k=-3;k<=3;k++)
            {
                double a=k*Math.PI/8, ca=side*Math.Cos(a), sa=Math.Sin(a);
                double x=side*center+(r+.35)*ca,y=(r+.35)*sa;
                Poly(x-2.65*ca+4.5*sa,y-2.65*sa-4.5*ca,
                    x+2.65*ca+4.5*sa,y+2.65*sa-4.5*ca,
                    x+2.65*ca-4.5*sa,y+2.65*sa+4.5*ca,
                    x-2.65*ca-4.5*sa,y-2.65*sa+4.5*ca);
            }
        Finish("Molded Tread Cleats",tw-12,Dark);
        Save();
        Wheel("DriveWheel",p["mainWheelDiameter"],tw*.43,true);
        Wheel("IdlerWheel",p["mainWheelDiameter"],tw*.43,false);
        Wheel("RoadWheel",p["roadWheelDiameter"],tw*.43,false);
        double roadZ=-(r-t)+p["roadWheelDiameter"]/2;
        New("TrackSidePlate");
        Start();
        Poly(-center-41,11,-center+10,43,center-10,43,center+41,11,
            center+30,-24,center-55,-25,-center-32,-19);
        Circle(-center,0,12); Circle(center,0,12);
        for(int k=-1;k<=1;k++) if(roadZ>-20) Circle(k*70.5,roadZ,6);
        Finish("Chamfered Axle Cover",5,Dark);
        Save();
        New("TrackAssembly",true);
        Add("RubberTrack",0,0,0,Side);
        Add("DriveWheel",-center,0,0,Side);
        Add("IdlerWheel",center,0,0,Side);
        for(int k=-1;k<=1;k++) Add("RoadWheel",k*70.5,0,roadZ,Side);
        Add("TrackSidePlate",0,31,0,Side);
        Add("TrackSidePlate",0,-31,0,Side);
        Save();

        New("MainBody");
        Start();
        Poly(-half+21,0,half-43,0,nose-7,shoulderZ*.47,nose,shoulderZ,
            frontTop,h, -half+22,h,-half,h-20,-half,24);
        Finish("Faceted Orange Enclosure",bw,Orange);
        Save();
        New("SidePanel");
        Start();
        Poly(-half+18,h*.73,-35,h*.73,half-48,h*.21,half-61,h*.09,
            half-87,h*.09,-48,h*.49,-half+18,h*.49);
        Finish("Folded Side Accent",4,Black);
        Start(); Slots(5,-112,h*.519,126,9);
        Finish("Recessed Vent Louvers",1.2,Dark,true,0,2);
        Start(); Slots(5,-112,h*.519,126,9);
        Finish("Reverse Face Louvers",1.2,Dark,true,0,-2,true);
        Save();
        Outline("RearServiceCover",bw-58,h*.51,13,4,Dark);
        Disk("ServiceFastener",8,1.8,Metal);
        Outline("DisplayModule",106,154,6,8,Black);
        Outline("ScreenGlass",91,138,4,2,Glass);
        Outline("FrontStatusBezel",32,75,6,7,Dark);
        Outline("FrontStatusLens",13,59,4,2,White);

        Disk("GimbalBase",76,8,White);
        Disk("GimbalTurret",57,12,Dark);
        Disk("GimbalColumn",39,6,White);
        Outline("CameraBracket",32,111,5,14,White);
        Outline("CameraHousing",45,50,8,45,White);
        New("CameraLens");
        Start(); Circle(0,0,17); Finish("Lens Barrel",8,Black);
        Start(); Circle(0,0,12); Finish("Optical Face",10,Glass);
        Save();
        New("FillLightLens");
        Start(); Circle(0,0,17); Finish("Illuminator Barrel",8,Black);
        Start(); Circle(0,0,10); Finish("Optical Face",10,Glass);
        Start(); for(int k=0;k<6;k++) Circle(13*Math.Cos(k*Math.PI/3),13*Math.Sin(k*Math.PI/3),1.55);
        Finish("Auxiliary Illuminators",9,White);
        Save();


        double camZ=p["gimbalHeight"]-25;
        New("CameraAssembly",true);
        Add("GimbalBase",0,0,4);
        Add("GimbalTurret",0,0,14);
        Add("GimbalColumn",0,0,23);
        Add("CameraBracket",0,0,camZ-25-7);
        Add("CameraHousing",0,53,camZ,Forward);
        Add("CameraHousing",0,-53,camZ,Forward);
        Add("CameraLens",27.5,53,camZ,Forward);
        Add("FillLightLens",27.5,-53,camZ,Forward);
        Save();

        double sl=p["sensorLength"], sy=p["sensorWidth"], sh=p["sensorHeight"];
        Outline("SensorFoot",sl+10,sy+10,6,5,Dark);
        New("AirQualitySensor");
        Start(); ChamferRect(sl,sy,6);
        Finish("Sensor Enclosure",sh,White);
        Start(); Slots(4,-sl*.24,-13,sl*.35,8);
        Finish("Intake Grille",1.6,Dark,true,0,sh/2);
        Start(); Slots(3,sl*.24,-12,sl*.30,8);
        Finish("Exhaust Grille",1.5,Dark,true,0,sh/2);
        Save();
        Disk("SensorStatusLED",5,1.4,Green);
        New("SensorAssembly",true);
        Add("SensorFoot",0,0,2.5);
        Add("AirQualitySensor",0,0,5+sh/2);
        Add("SensorStatusLED",sl/2-10,15,5+sh+.7);
        Save();

        New("TrackedRobot",true);
        Add("Chassis",0,0,0);
        double bumperX=(p["overallLength"]+p["chassisLength"])/4;
        Add("Bumper",bumperX,0,0);
        Add("Bumper",-bumperX,0,0);
        Add("TrackAssembly",0,yTrack,trackZ);
        Add("TrackAssembly",0,-yTrack,trackZ);
        foreach(int side in new[]{-1,1})
            foreach(int end in new[]{-1,1})
                Add("TrackMount",end*101,side*deckWidth/2,0,side>0?Forward:Rear);
        Add("MainBody",0,0,thick/2,Side);
        foreach(int side in new[]{-1,1})
        {
            Add("SidePanel",0,side*(bw/2+2),thick/2,Side);
            foreach(int end in new[]{-1,1})
                Add("ServiceFastener",end<0?-183:133,side*(bw/2+4.9),
                    thick/2+(end<0?h*.68:h*.23),Side);
        }
        double coverZ=thick/2+h*.49;
        Add("RearServiceCover",-half-2,0,coverZ,Rear);
        foreach(int sygn in new[]{-1,1})
            foreach(int zsgn in new[]{-1,1})
                Add("ServiceFastener",-half-4.9,sygn*(bw-78)/2,coverZ+zsgn*h*.215,Rear);
        Add("DisplayModule",screenX+4*s,0,screenZ+4*c,screenFrame);
        Add("ScreenGlass",screenX+9*s,0,screenZ+9*c,screenFrame);
        double statusZ=thick/2+shoulderZ+8;
        double statusX=nose-8*c/s;
        Add("FrontStatusBezel",statusX+3.5*s,0,statusZ+3.5*c,screenFrame);
        Add("FrontStatusLens",statusX+8*s,0,statusZ+8*c,screenFrame);
        Add("CameraAssembly",frontTop-48,0,top);
        Add("SensorAssembly",-half+78,46,top);
        Save();
    }

    public void Audit()
    {
        for(int i=documents.Count-1;i>=0;i--) sw.CloseDoc(documents[i]);
        int errors=0,warnings=0;
        doc=(IModelDoc2)sw.OpenDoc6(paths["TrackedRobot"],2,1,"",ref errors,ref warnings);
        if(doc==null || errors!=0) throw new InvalidOperationException("Reopen code "+errors);
        notes.Add("Reopen warning code: "+warnings);
        notes.Add("ForceRebuild3: "+doc.ForceRebuild3(false));
        var assembly=(IAssemblyDoc)doc;
        notes.Add("Components including nested: "+assembly.GetComponentCount(false));
        var manager=(IInterferenceDetectionMgr)assembly.InterferenceDetectionManager;
        manager.TreatCoincidenceAsInterference=false;
        manager.TreatSubAssembliesAsComponents=false;
        var hits=manager.GetInterferences() as object[];
        notes.Add("Interferences: "+(hits==null?0:hits.Length));
        if(hits!=null)
            foreach(IInterference hit in hits)
            {
                var names=new List<string>();
                foreach(IComponent2 component in (object[])hit.Components) names.Add(component.Name2);
                notes.Add((hit.Volume*1e9).ToString("0.000")+" mm^3  "+string.Join(" / ",names));
            }
        manager.Done();
        string export=Path.Combine(root,"exports");
        SaveAs(Path.Combine(export,"TrackedRobot.step"));
        doc.SetUserPreferenceToggle(131,false);
        var light=doc.GetLightSourceName(0);
        doc.SetAmbientLightProperties(light,.58,0,0,16777215,true,false);
        var viewNames=new[]{"Isometric","Front","Side","Rear"};
        var rotations=new[]{ new[]{-.707,-.408,.577,.707,-.408,.577,0.0,.816,.577},
            new[]{0.0,0,1,1,0,0,0,1,0}, new[]{1.0,0,0,0,0,-1,0,1,0},
            new[]{0.0,0,-1,-1,0,0,0,1,0} };
        for(int i=0;i<viewNames.Length;i++)
        {
            var a=new double[16]; Array.Copy(rotations[i],a,9); a[12]=1;
            var v=(IModelView)doc.ActiveView;
            v.Orientation3=(MathTransform)math.CreateTransform(a);
            doc.ViewZoomtofit2();
            doc.GraphicsRedraw2();
            if(!doc.SaveBMP(Path.Combine(export,viewNames[i]+".bmp"),1400,1050))
                throw new InvalidOperationException("Image "+viewNames[i]);
        }
        var iso=new double[16]; Array.Copy(rotations[0],iso,9); iso[12]=1;
        ((IModelView)doc.ActiveView).Orientation3=(MathTransform)math.CreateTransform(iso);
        doc.ViewZoomtofit2();
        doc.GraphicsRedraw2();
        SaveAs(paths["TrackedRobot"]);
        File.WriteAllLines(Path.Combine(export,"Validation.txt"),notes.ToArray());
    }
}




