using System.Collections.Generic;
using UnityEngine;

// One batch per room or movable part. Measurements are in the apartment's world units.
internal sealed class HouseMesh
{
    public readonly GameObject Node;
    readonly List<Vector3> vertices = new();
    readonly List<Color32> colors = new();
    readonly List<int> indices = new();
    public const int Ink = 0x251f23, Cream = 0xe7d59b, Brass = 0xb18950, Wood = 0x654333;
    public const int Glow = 1, Tile = 2, Grain = 3;

    public HouseMesh(Transform parent, string name, float x = 0, float y = 0, float z = 0)
    {
        Node = new GameObject(name);
        Node.transform.SetParent(parent, false);
        Node.transform.localPosition = new Vector3(x,y,z);
    }

    public BoxCollider Bounds(float x, float y, float z, float w, float h, float d)
    {
        var box = Node.AddComponent<BoxCollider>();
        box.center = new Vector3(x,y,z);
        box.size = new Vector3(w,h,d);
        return box;
    }

    void Face(Vector3 a, Vector3 b, Vector3 c, Vector3 d, int rgb, int finish)
    {
        int n = vertices.Count;
        vertices.Add(a); vertices.Add(b); vertices.Add(c); vertices.Add(d);
        var color = new Color32((byte)(rgb >> 16),(byte)(rgb >> 8),(byte)rgb,(byte)finish);
        for (int i=0;i<4;i++) colors.Add(color);
        indices.Add(n); indices.Add(n+1); indices.Add(n+2);
        indices.Add(n); indices.Add(n+2); indices.Add(n+3);
    }

    public void Box(float x,float y,float z,float w,float h,float d,int color,int finish=0,bool solid=false,float taper=1)
    {
        if (solid) Bounds(x,y,z,w,h,d);
        float r=w*.5f, s=d*.5f, l=y-h*.5f, u=y+h*.5f;
        Vector3 a=new(x-r,l,z-s), b=new(x-r,l,z+s), c=new(x+r,l,z+s), e=new(x+r,l,z-s);
        r*=taper; s*=taper;
        Vector3 A=new(x-r,u,z-s), B=new(x-r,u,z+s), C=new(x+r,u,z+s), E=new(x+r,u,z-s);
        Face(A,B,C,E,color,finish); Face(a,e,c,b,color,finish);
        Face(a,b,B,A,color,finish); Face(c,e,E,C,color,finish);
        Face(b,c,C,B,color,finish); Face(e,a,A,E,color,finish);
    }

    // Pixel lettering cut into horizontal runs. Wall normals: west, east, south, north.
    public enum Facing { West, East, South, North }
    const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789-";
    static readonly string[] Font = {
        "25755","65656","34443","65556","74647","74644","34553","55755","72227","11152",
        "55655","44447","57755","57775","25552","65644","25573","65655","34216","72222",
        "55557","55552","55575","55255","55222","71247","75557","26227","71247","71317",
        "55711","74617","74657","71122","75757","75717","00700"
    };
    public void Sign(string label,float x,float y,float z,float unit,Facing facing=Facing.West,int ink=Cream)
    {
        bool side=facing==Facing.West || facing==Facing.East;
        float dir=facing==Facing.West || facing==Facing.South ? 1 : -1;
        float length=(label.Length*4+1)*unit;
        Box(x,y,z,side?.045f:length,7*unit,side?length:.045f,Ink);
        for(int i=0;i<label.Length;i++)
        {
            int k=Alphabet.IndexOf(label[i]);
            if (k<0) continue;
            for (int row=0; row<5;row++)
            {
                int bits=Font[k][row]-'0';
                for(int col=0;col<3;col++)
                {
                    if ((bits & (4>>col))==0) continue;
                    int start=col;
                    while(col<2 && (bits & (4>>(col+1)))!=0) col++;
                    float left=(4*i+start-2*label.Length+.5f)*unit*dir;
                    float right=left+(col-start+1)*unit*dir;
                    float top=y+(2.5f-row)*unit;
                    Vector3 Corner(float u,float v) => side
                        ? new Vector3(x-.032f*dir,v,z-u)
                        : new Vector3(x+u,v,z-.032f*dir);
                    Face(Corner(left,top-unit),Corner(left,top),Corner(right,top),Corner(right,top-unit),ink,Glow);
                }
            }
        }
    }

    internal void DrawIn(Headshot photo, Vector3 offset) => photo.Draw(vertices, colors, indices, offset);

    public Mesh Bake(Material material)
    {
        var mesh = new Mesh { name = Node.name };
        if (vertices.Count > 65535) mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
        mesh.SetVertices(vertices); mesh.SetColors(colors); mesh.SetTriangles(indices,0);
        mesh.RecalculateNormals();
        Node.AddComponent<MeshFilter>().sharedMesh = mesh;
        Node.AddComponent<MeshRenderer>().sharedMaterial = material;
        return mesh;
    }
}
