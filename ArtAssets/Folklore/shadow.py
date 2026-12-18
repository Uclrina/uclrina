"""Faceless patrol. Renderer remains on the dedicated CCTV layer."""
import sys
from pathlib import Path
sys.path.insert(0,str(Path(__file__).resolve().parent))
import meshkit
from tailor import *
meshkit.out=out.parent/'B2Preview'
coal='191f23'
for s in [-1,1]:
    x=.115*s
    sweep([(x,0,.91),(x*1.13,-.047-.056*s,.52),(x*1.27,.029-.068*s,.214),(x*1.29,.011-.077*s,.082)],[.113,.081,.051,.061],coal,16)
    ball(.143*s,-.079-.077*s,.057,.082,.151,.057,ink)
    sweep([(.204*s,-.033,1.476),(.271*s,-.059,1.373),(.306*s,.031*s,1.09),(.319*s,-.08,.821-.045*s)],[.086,.087,.068,.063],coal,18)
    claws(.319*s,-.09,.762-.045*s,s,'272528',.244)
    for k in range(7):
        x=s*(.113+.02*k)
        sweep([(x,-.07,1.54),(x+.056*s,-.128,1.441),(x+.073*s,-.119,1.336-.078*sin(k*3))],[.009,.016,.0005],ink,7)
drape(0,0,[(.425,.293,.193,.036),(.654,.238,.169,.014),(.89,.202,.168), (1.08,.167,.121), (1.312,.205,.151,-.014), (1.462,.246,.16,-.044),(1.527,.169,.131,-.083),(1.56,.089,.086,-.105)],coal,18,.044)
for j in range(55):
    a=j*tau/55
    x=.291*cos(a);y=.186*sin(a)+.036
    tube([(.89*x,.89*y,.602),(x,y,.44),(x*1.13,y+.041,rng(.194,.433))],[.032,.021,.001],coal,6)
loft(.023,0,[(1.49,.059,.067,-.119),(1.582,.082,.114,-.166),(1.635,.114,.128,-.18),(1.746,.131,.146,-.158),(1.826,.099,.119,-.144),(1.862,.056,.061,-.145),(1.87,.017,.014,-.146)],'202528',40)
finish(4,'Corridor-Silhouette')
bpy.context.preferences.filepaths.save_version=0
bpy.ops.wm.save_as_mainfile(filepath=str(home/'Silhouette.blend'))

