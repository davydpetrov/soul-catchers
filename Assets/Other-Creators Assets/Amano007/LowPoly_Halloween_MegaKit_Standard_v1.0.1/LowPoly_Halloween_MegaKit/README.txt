Low Poly Halloween MegaKit v1.0.1 - Standard edition
===================================================

FREE (name your own price, from $0): 30 hand-picked assets from every family, GLB / FBX / OBJ.

Low poly Halloween props for games, prototypes and renders (Godot, Unity, Unreal, Blender...).
A graveyard (gravestones, crosses, iron fences and gate, crypt, mausoleum, coffins, open graves, urns),
pumpkins (plain, carved and glowing, stacks, crates, a cart), a MODULAR haunted house kit (walls, broken
windows, doors, floors, stairs, roofs, chimney, stained glass), haunted furniture (cobweb chandelier, mirrors,
faceless paintings, clock, piano, dust-sheet furniture), witchcraft (cauldrons, brooms, grimoires, potions,
crystal ball), dead trees, crow and bat figurines, candles and lanterns, party decorations and candy, bones
and cages. Objects only: no characters.
Part of the "Amano Props" series: same scale and same 2 m grid in every pack.

CONTENTS
  Models/GLB/   glTF binary (recommended: Godot 4, Unity with glTFast, Three.js, Unreal 5)
  Models/FBX/   FBX (Unity, Unreal, Blender) - the palette texture sits next to the models and loads automatically
  Models/OBJ/   OBJ + MTL
  Textures/     props_palette.png + props_emission.png (glow map)
                + 3 alternative palettes with their glow maps: _night / _pastel / _blood
  Docs/         STYLE_GUIDE.txt + Palette_Chart.png

CHANGELOG
  1.0.1  OBJ + FBX: textures load automatically (palette next to the FBX files, .mtl paths to Textures/)
  1.0.0  initial release (231 assets in Complete / Pro)

SPECS
  - Real-world scale in meters, Y-up on export (Z-up inside Blender), origin on the floor at the center of
    the object, front of every object = -Y in Blender.
  - Modular kit: walls 2 m wide x 3 m high x 0.2 m thick (centered on the grid line), floors 2 x 2 m with the
    top at height 0, stairs climb 3 m over 4 m, roof pieces cover a 2 x 2 m cell. 2 m grid.
  - Wall items (Torch_Wall, Wall_Sconce, Portrait_*, Mirror_*, Shackles_Wall...) have their back on the wall
    plane (local y = 0). Hanging items (Chandelier_Cobweb, Lantern_Hanging, Cage_Hanging, Bat_Hanging...)
    have their origin at the ceiling hook. Tabletop items have their origin at their base.
  - One shared material / one palette texture for the whole pack. Use nearest / point filtering.
  - Flames, carved pumpkins, stained glass, potions, crystals and the cauldron use the emission map
    (Textures/props_emission.png, also embedded in every GLB as the emissive texture).
  - Moving parts are separate child objects with the pivot on the hinge:
      Gate_Iron -> Gate_Iron_Left / Gate_Iron_Right (rotate on local Z)
      Door_Haunted -> Door_Haunted_Leaf, Crypt -> Crypt_Door, Wardrobe_Creaky -> Wardrobe_Creaky_Door (local Z)
      Coffin_Open -> Coffin_Open_Lid, Trunk_Old -> Trunk_Old_Lid (local X)
  - 4 free color palettes with the same UVs: Classic (props_palette.png), Night, Pastel and Blood
    (props_palette_<name>.png). Each one has a matching emission map (props_emission_<name>.png):
    swap both images to recolor the whole pack.
  - See Docs/STYLE_GUIDE.txt for the palette table and naming rules.

ASSETS (30)
  [Graveyard] Gravestone_Round  (216 faces)
  [Graveyard] Gravestone_Cross_Stone  (104 faces)
  [Graveyard] Gravestone_Broken  (264 faces)
  [Graveyard] Coffin_Closed  (360 faces)
  [Graveyard] Fence_Iron  (656 faces)
  [Graveyard] Grave_Mound  (374 faces)
  [Haunted_Modular] Wall_Door  (514 faces)
  [Pumpkins] Pumpkin_Medium  (582 faces)
  [Pumpkins] Pumpkin_Small  (342 faces)
  [Pumpkins] Pumpkin_Carved_Happy  (655 faces)
  [Pumpkins] Pumpkin_Carved_Scary  (679 faces)
  [Pumpkins] Pumpkin_Stack  (1668 faces)
  [Haunted_Modular] Wall_Plain  (208 faces)
  [Haunted_Modular] Wall_Window_Broken  (637 faces)
  [Haunted_Modular] Floor_Wood  (244 faces)
  [Haunted_Modular] Door_Haunted  (554 faces)
  [Haunted_Furniture] Chair_Highback  (324 faces)
  [Haunted_Furniture] Mirror_Ornate  (165 faces)
  [Haunted_Furniture] Cobweb_Corner  (402 faces)
  [Witchcraft] Cauldron_Bubbling  (559 faces)
  [Witchcraft] Broom_Leaning  (115 faces)
  [Witchcraft] Potion_Round_Green  (106 faces)
  [Bones] Skull  (379 faces)
  [Nature] Tree_Dead_Medium  (308 faces)
  [Nature] Crow_Perched  (260 faces)
  [Lighting] Candle_Group  (564 faces)
  [Lighting] Lantern_Iron  (206 faces)
  [Party] Candy_Bucket_Pumpkin  (650 faces)
  [Party] Candy_Pile  (622 faces)
  [Bones] Bone_Pile  (1627 faces)

LICENSE
  See LICENSE.txt. You may use these assets in personal and commercial projects.
  You may not resell or redistribute the assets themselves, even modified.
