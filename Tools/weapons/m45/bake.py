import bpy,sys,time
sys.path.insert(0,__import__('os').path.dirname(__import__('os').path.abspath(__file__))); import mat
bl,mode,res,sm=sys.argv[1],sys.argv[2],int(sys.argv[3]),int(sys.argv[4])
bpy.ops.wm.open_mainfile(filepath=bl); s=bpy.context.scene; s.render.engine='CYCLES'; s.cycles.samples=sm; s.cycles.use_denoising=False; s.render.threads_mode='FIXED'; s.render.threads=4
o=bpy.data.objects['M45']; img=bpy.data.images.new('b',res,res,float_buffer=False,is_data=mode!='col')
if mode=='col': img.colorspace_settings.name='sRGB'
for m in o.data.materials:
    mat.build(m,mode); n=m.node_tree.nodes.new('ShaderNodeTexImage'); n.image=img; m.node_tree.nodes.active=n
o.select_set(True); bpy.context.view_layer.objects.active=o; s.render.bake.margin=10
t=time.time(); bpy.ops.object.bake(type='NORMAL' if mode=='nrm' else 'EMIT'); img.filepath_raw=__import__('os').path.join(__import__('os').path.dirname(__import__('os').path.abspath(__file__)),f'bk_{mode}.png'); img.file_format='PNG'; img.save(); print(mode,time.time()-t)
