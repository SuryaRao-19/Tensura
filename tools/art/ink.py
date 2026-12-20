"""Integer pixel brush. Coordinates are explicit, with no image inputs."""
from PIL import Image, ImageDraw

class Brush:
    def __init__(self, design, w, h, scale=1, dx=0, dy=0):
        self.img = Image.new('RGBA', (w,h))
        self.d = ImageDraw.Draw(self.img)
        self.colors = ['#'+hexcode for hexcode in design.palette]
        self.k = scale
        self.dx = dx
        self.dy = dy

    def xy(self, pts):
        return [(round(x*self.k+self.dx),round(y*self.k+self.dy)) for x,y in zip(pts[::2],pts[1::2])]

    def p(self, col,*pts, edge=None):
        self.d.polygon(self.xy(pts),self.colors[col],self.colors[edge] if edge is not None else None)

    def line(self, col,*pts,w=1):
        self.d.line(self.xy(pts),self.colors[col],max(1,round(w*self.k)))

    def oval(self,col,*pts,edge=None):
        self.d.ellipse(self.xy(pts),self.colors[col],self.colors[edge] if edge is not None else None)

    def box(self,col,*pts):
        self.d.rectangle(self.xy(pts),self.colors[col])
