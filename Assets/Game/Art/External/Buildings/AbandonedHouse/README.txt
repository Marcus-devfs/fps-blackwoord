ABANDONED HOUSE - Realistic Overgrown Two-Storey House (free, CC0)
====================================================================

A realistic abandoned two-storey house: weathered wood siding, cracked plaster with exposed brick, a sagging
porch roof, broken and boarded-up windows, holes in the roof, ivy climbing the walls, weeds, rubble, a rusty
bike and an old tire - on its own patch of ground, ready to drop into a scene.

CONTENTS
  GLB/casa_abandonada.glb          Whole house in one file, 1024 px PBR textures embedded (Godot, Unity, web, Roblox...)
  OBJ/casa_abandonada.obj + .mtl   Same model as OBJ, with 1024 px textures next to it
  Texturas2048/                    All textures at 2048 x 2048
  Blender/casa_abandonada.blend    Blender scene (made in Blender 5.3) using the 2048 textures from Texturas2048/
  preview.png

MODEL
  64,578 triangles, 33 meshes (walls, roof, porch, windows, door, chimney, vegetation, rubble, props...)
  16 PBR materials, one texture set each
  Real-world scale in meters, ground at height 0, front of the house facing -X (Blender)
  Footprint of the house about 7.5 x 11.5 m, ridge at 8.4 m; ground patch about 18.5 x 19.5 m
  The front door (Casa_Porta) is a separate mesh with its pivot on the hinges in the .blend

TEXTURE NAMES (casa_<part>_<map>.png)
  _textura      Base Color (sRGB). The vegetation one has an alpha channel: use alpha clip / cutout (~0.4)
  _normal       Normal map, OpenGL (Y+) convention. For DirectX engines (Unreal) flip the green channel
  _rugosidade   Roughness
  _metal        Metallic
  Parts: alvenaria = brick, entulho = rubble, estrutura = roof frame/eaves, fachada = front wall,
  fundos = back wall, interior = interior walls, janelas = windows/door/pipes, lado_esquerdo = left wall,
  objetos = props, reboco = plaster, telhado = roof, terreno = ground, varanda = porch, vegetacao = plants/ivy

LICENSE
  CC0 1.0 Universal (Public Domain) - see LICENSE.txt. Free for personal and commercial use, no credit required.
