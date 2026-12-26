import bpy,sys,math
# spec: base colour, roughness, edge colour, edge roughness, wear, metal
SP=dict(slide=((.056,.060,.070),.27,(.50,.49,.46),.24,1.35,1),frame=((.066,.069,.076),.36,(.48,.47,.44),.27,1.35,1),steel=((.085,.088,.095),.36,(.45,.44,.42),.27,.8,1),control=((.050,.053,.060),.38,(.46,.45,.42),.27,1.25,1),
 sight=((.02,.02,.022),.55,(.2,.2,.2),.4,.35,1),dot=((.80,.80,.70),.45,(.8,.8,.7),.45,0,0),barrel=((.36,.355,.345),.26,(.55,.54,.52),.22,.5,1),mag=((.075,.078,.085),.36,(.42,.41,.39),.28,.9,1),
 brass=((.72,.48,.20),.28,(.85,.65,.35),.22,.4,1),screw=((.11,.11,.115),.34,(.5,.49,.46),.28,1.3,1),grip=((.115,.048,.021),.46,(.23,.105,.045),.42,1.0,0))
class N:
    def __init__(s,nt): s.t=nt
    def __call__(s,ty,inp=None,**k):
        n=s.t.nodes.new(ty)
        for a,b in k.items(): setattr(n,a,b)
        for a,b in (inp or {}).items():
            i=n.inputs[a]
            if isinstance(b,bpy.types.NodeSocket): s.t.links.new(b,i)
            else: i.default_value=b
        return n
    def m(s,op,a,b=None,c=None,clamp=False):
        n=s.t.nodes.new('ShaderNodeMath'); n.operation=op; n.use_clamp=clamp
        for i,v in enumerate((a,b,c)):
            if v is None: continue
            if isinstance(v,bpy.types.NodeSocket): s.t.links.new(v,n.inputs[i])
            else: n.inputs[i].default_value=v
        return n.outputs[0]
    def ramp(s,v,a,b): return s('ShaderNodeMapRange',{'Value':v,'From Min':a,'From Max':b,'To Min':0,'To Max':1},interpolation_type='SMOOTHSTEP').outputs[0]
    def mix(s,f,a,b,bt='MIX'):
        n=s.t.nodes.new('ShaderNodeMix'); n.data_type='RGBA'; n.blend_type=bt
        for i,v in ((0,f),(6,a),(7,b)):
            if isinstance(v,bpy.types.NodeSocket): s.t.links.new(v,n.inputs[i])
            elif i==0: n.inputs[0].default_value=v
            else: n.inputs[i].default_value=(*v,1) if len(v)==3 else v
        return n.outputs[2]
def build(m,mode):
    """mode: shade | col | orm (R metal, G ao, B rough)"""
    k=m.name.split('.')[0]; c,ro,ec,er,wear,met=SP[k]
    m.use_nodes=True; nt=m.node_tree; nt.nodes.clear(); q=N(nt)
    P=q('ShaderNodeNewGeometry'); pos=P.outputs['Position']; sx=q('ShaderNodeSeparateXYZ',{0:pos}); X,Y,Z=sx.outputs
    ns=q('ShaderNodeSeparateXYZ',{0:P.outputs['True Normal']})
    def noise(sc,det=4,r=.55,vec=pos): return q('ShaderNodeTexNoise',{'Vector':vec,'Scale':sc,'Detail':det,'Roughness':r}).outputs[0]
    bev=q('ShaderNodeBevel',{'Radius':.75},samples=8).outputs[0]
    d=q('ShaderNodeVectorMath',{0:bev,1:P.outputs['True Normal']},operation='DOT_PRODUCT').outputs['Value']
    ao=q('ShaderNodeAmbientOcclusion',{'Distance':6.0},samples=12).outputs['AO']
    ao2=q('ShaderNodeAmbientOcclusion',{'Distance':1.6},samples=8,only_local=False).outputs['AO']
    edge=q.ramp(q.m('SUBTRACT',1.0,d),.02,.16)
    edge=q.m('MULTIPLY',edge,q.ramp(ao2,.55,.9))
    n1=noise(.32,5,.62); n2=noise(1.4,5,.6); n3=noise(.06,4,.6)
    wm=q.m('MULTIPLY',edge,q.ramp(q.m('ADD',q.m('MULTIPLY',n1,.7),q.m('MULTIPLY',n2,.3)),.40,.60))
    # fine scratches, along the slide and random
    st=q('ShaderNodeMapping',{'Vector':pos,'Rotation':(0,.12,0),'Scale':(.05,3.2,3.2)}).outputs[0]; sc1=q.ramp(noise(1.0,3,.5,st),.66,.70)
    st2=q('ShaderNodeMapping',{'Vector':pos,'Rotation':(0,1.1,0),'Scale':(.06,2.2,2.6)}).outputs[0]; sc2=q.ramp(noise(1.0,3,.5,st2),.69,.72)
    scr=q.m('MULTIPLY',q.m('MAXIMUM',sc1,sc2),q.ramp(n3,.42,.62))
    side=q('ShaderNodeCombineXYZ',{0:q.m('DIVIDE',q.m('ADD',X,30.0),220.0),1:q.m('DIVIDE',q.m('ADD',Z,125.0),160.0)}).outputs[0]
    im=q('ShaderNodeTexImage',{'Vector':side},interpolation='Cubic'); im.image=bpy.data.images.load(__import__('os').path.join(__import__('os').path.dirname(__import__('os').path.abspath(__file__)),'side.png'),check_existing=True); im.image.colorspace_settings.name='Non-Color'
    ir=q('ShaderNodeSeparateColor',{0:im.outputs[0]}).outputs
    left=q.m('GREATER_THAN',ns.outputs[1],.6); right=q.m('LESS_THAN',ns.outputs[1],-.6)
    height=q.m('MULTIPLY',noise(2.2,3,.5),.05)
    if k=='grip':
        ck=q('ShaderNodeTexImage',{'Vector':side}); ck.image=bpy.data.images.load(__import__('os').path.join(__import__('os').path.dirname(__import__('os').path.abspath(__file__)),'chk.png'),check_existing=True); ck.image.colorspace_settings.name='Non-Color'
        chk=ck.outputs[0]
        gv=q('ShaderNodeMapping',{'Vector':pos,'Rotation':(0,-math.radians(17.5),0),'Scale':(1.0,1.0,.075)}).outputs[0]
        g1=noise(.55,6,.62,gv); g2=noise(2.6,4,.6,gv)
        base=q.mix(q.ramp(g1,.35,.65),(.060,.022,.010),(.175,.078,.034)); base=q.mix(q.m('MULTIPLY',q.ramp(g2,.5,.7),.55),base,(.045,.017,.008))
        hand=q.ramp(n3,.35,.7)
        base=q.mix(q.m('MULTIPLY',hand,.35),base,(.07,.028,.013))
        tip=q.m('MULTIPLY',q.ramp(ir[2],.62,1.0),chk); base=q.mix(q.m('MULTIPLY',tip,.45),base,(.25,.125,.06))
        base=q.mix(q.m('MULTIPLY',q.m('SUBTRACT',1.0,q.ramp(ir[2],.05,.35)),chk),base,(.016,.007,.004))
        base=q.mix(q.m('MULTIPLY',wm,.6),base,ec)
        rough=q.m('ADD',.40,q.m('ADD',q.m('MULTIPLY',g2,.18),q.m('MULTIPLY',chk,.08)))
        height=q.m('ADD',q.m('MULTIPLY',ir[2],.42),q.m('MULTIPLY',g2,.03)); metal=0.0
    else:
        tone=q.mix(q.ramp(n1,.3,.7),[x*.82 for x in c],[x*1.22 for x in c])
        # holster wear: broad bright rub near the muzzle and on the flats
        rub=q.m('MULTIPLY',q.ramp(n3,.5,.72),.22*wear)
        base=q.mix(rub,tone,[x*.5 for x in ec])
        eng=q.m('MAXIMUM',q.m('MULTIPLY',ir[0],left),q.m('MULTIPLY',ir[1],right)) if k in('slide','frame') else 0.0
        w=q.m('MINIMUM',1.0,q.m('ADD',q.m('MULTIPLY',wm,min(1,.9*wear)),q.m('MULTIPLY',scr,.35*wear)))
        base=q.mix(w,base,ec)
        cav=q.m('SUBTRACT',1.0,q.ramp(ao2,.25,.7)); base=q.mix(q.m('MULTIPLY',cav,.75),base,(.012,.010,.009))
        rough=q.m('ADD',ro-.05,q.m('MULTIPLY',n2,.16)); rough=q('ShaderNodeMix',{0:w,2:rough,3:er}).outputs[0]
        rough=q('ShaderNodeMix',{0:q.m('MULTIPLY',cav,.8),2:rough,3:.8}).outputs[0]
        metal=float(met)
        if k in('slide','frame'):
            base=q.mix(q.m('MULTIPLY',eng,.6),base,(.02,.018,.016)); height=q.m('SUBTRACT',height,q.m('MULTIPLY',eng,.16))
        if k=='brass': base=q.mix(q.m('GREATER_THAN',X,0) if False else q.ramp(n1,.6,.8),base,(.45,.27,.10))
        height=q.m('SUBTRACT',height,q.m('MULTIPLY',scr,.02))
    out=q('ShaderNodeOutputMaterial')
    bump=q('ShaderNodeBump',{'Height':height,'Strength':1.0,'Distance':1.0})
    if mode in('shade','nrm'):
        b=q('ShaderNodeBsdfPrincipled',{'Base Color':base,'Roughness':rough,'Metallic':metal,'Normal':bump.outputs[0]}); nt.links.new(b.outputs[0],out.inputs[0])
    else:
        if mode=='col': col=base if isinstance(base,bpy.types.NodeSocket) else None
        else: col=q('ShaderNodeCombineColor',{0:metal,1:ao,2:rough}).outputs[0]
        e=q('ShaderNodeEmission',{0:col}); nt.links.new(e.outputs[0],out.inputs[0])
