import sys; sys.path.insert(0,'tools')
from pixellab import Client
c=Client()
T=[("pale sandy ochre dry earth, fine dust, very low contrast, soft and calm","slightly darker pale beige dry cracked earth, thin faint hairline cracks, very low contrast"),
("pale sandy ochre dry earth, fine dust, very low contrast, soft and calm","low sparse dry straw-coloured grass on sandy earth, muted yellow-olive, low contrast")]
for a,b in T: print(c.call("create_topdown_tileset",{"lower_description":a,"upper_description":b,"tile_size":{"width":32,"height":32},"shading":"flat shading","detail":"low detail","enhance":False,"raggedness":0.8})[:42])
for n,d,w,h in [("bones","sun-bleached cattle skull and two rib bones lying on the ground",40,32),("pebbles","few small scattered warm grey pebbles on the ground",32,32),("tuft","small tuft of dry straw-yellow grass",32,32),("bush","low thorny leafless caatinga shrub, pale brown twigs",56,48),("fence_post","weathered wooden fence post with rope, rural northeastern Brazil",32,48)]:
    print(n, c.call("create_map_object",{"description":d,"width":w,"height":h,"view":"low top-down","shading":"medium shading","detail":"medium detail","outline":"single color outline"})[:42].replace("\n"," | "))
