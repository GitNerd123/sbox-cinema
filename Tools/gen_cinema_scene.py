"""Generates Assets/scenes/cinema.scene (lobby + theater) from Assets/scenes/test.scene's engine objects.
Run with the editor NOT in play mode, then reload the scene:  python Tools/gen_cinema_scene.py"""
import json, uuid, copy

SRC = 'Assets/scenes/test.scene'
OUT = 'Assets/scenes/cinema.scene'
NS = uuid.UUID('6f1a0c0e-0000-4000-8000-000000000001')
def gid(n): return str(uuid.uuid5(NS, n))

scene = json.load(open(SRC, encoding='utf-8'))
keep = ('Scene Information', 'Sun', '2D Skybox', 'Game', 'Hud', 'Main Camera', 'Spawn Point')
objs = [o for o in scene['GameObjects'] if o['Name'] in keep]
tmpl = [o for o in scene['GameObjects'] if o['Name'] == 'Ground'][0]
rend_t = [c for c in tmpl['Components'] if c['__type'] == 'Sandbox.ModelRenderer'][0]
coll_t = [c for c in tmpl['Components'] if c['__type'] == 'Sandbox.BoxCollider'][0]

def vec(v): return ','.join(f'{x:g}' for x in v)

def base(name, pos, scale=(1, 1, 1), rot='0,0,0,1', tags='', comps=None, children=None):
    return {"__guid": gid(name), "__version": 2, "Flags": 0, "Name": name, "Position": vec(pos), "Rotation": rot,
            "Scale": vec(scale), "Tags": tags, "Enabled": True, "NetworkMode": 2, "NetworkFlags": 0,
            "NetworkOrphaned": 0, "NetworkTransmit": True, "OwnerTransfer": 1,
            "Components": comps or [], "Children": children or []}

def renderer(name, tint):
    r = copy.deepcopy(rend_t); r['__guid'] = gid(name + '/r'); r['Tint'] = tint; return r

def collider(name):
    c = copy.deepcopy(coll_t); c['__guid'] = gid(name + '/c'); return c

def box(name, center, size, tint, solid=True):
    """Dev box: models/dev/box.vmdl is a 50 unit cube."""
    comps = [renderer(name, tint)]
    if solid: comps.append(collider(name))
    return base(name, center, tuple(s / 50 for s in size), tags='solid' if solid else '', comps=comps)

def comp(typ, name, **props):
    d = {"__type": typ, "__guid": gid(name), "__enabled": True, "Flags": 0}
    d.update(props); return d

WALL = '0.86,0.8,0.68,1'
H = 520          # ceiling height
HW = 600         # half width of the building (y)
TX = 1400        # theater depth: x 0..TX
LX = -700        # lobby: x LX..0
CX = (TX + LX) / 2
LEN = TX - LX
out = []
out.append(box('Floor', (CX, 0, -10), (LEN + 40, 2 * HW + 40, 20), '0.45,0.08,0.1,1'))
out.append(box('Ceiling', (CX, 0, H + 10), (LEN + 40, 2 * HW + 40, 20), '0.25,0.2,0.18,1'))
out.append(box('Wall North', (CX, HW + 10, H / 2), (LEN + 40, 20, H), WALL))
out.append(box('Wall South', (CX, -HW - 10, H / 2), (LEN + 40, 20, H), WALL))
out.append(box('Wall West', (LX - 10, 0, H / 2), (20, 2 * HW + 40, H), WALL))
out.append(box('Wall East', (TX + 10, 0, H / 2), (20, 2 * HW + 40, H), '0.12,0.06,0.07,1'))
side = HW - 80
out.append(box('Divider Left', (0, -(80 + side / 2), H / 2), (20, side, H), WALL))
out.append(box('Divider Right', (0, 80 + side / 2, H / 2), (20, side, H), WALL))
out.append(box('Divider Lintel', (0, 0, (220 + H) / 2), (20, 160, H - 220), WALL))
out.append(box('Door Frame Left', (0, -82, 110), (24, 4, 220), '0.5,0.35,0.15,1', solid=False))
out.append(box('Door Frame Right', (0, 82, 110), (24, 4, 220), '0.5,0.35,0.15,1', solid=False))
# lobby dressing
out.append(box('Ticket Counter', (-550, 380, 55), (60, 300, 110), '0.35,0.2,0.12,1'))
out.append(box('Lobby Bench', (-350, -520, 22), (60, 200, 44), '0.3,0.12,0.14,1'))
for i, (y, t) in enumerate([(-300, '0.9,0.75,0.2,1'), (0, '0.2,0.5,0.8,1'), (300, '0.8,0.25,0.25,1')]):
    out.append(box(f'Poster {i + 1}', (LX + 4, y, 200), (6, 160, 230), t, solid=False))
out.append(box('Aisle Light Strip L', (700, -80, 1), (1300, 4, 2), '1,0.85,0.4,1', solid=False))
out.append(box('Aisle Light Strip R', (700, 80, 1), (1300, 4, 2), '1,0.85,0.4,1', solid=False))

# --- screen: 800 x 450 units (16:9) on the east wall, a 1920x1080 panel at scale 800/1920
SW = 800
SC = SW / (1920 * 0.05)   # WorldPanel.ScreenToWorldScale: one panel pixel is 0.05 units
SZ = 270
out.append(box('Screen Frame', (TX - 6, 0, SZ), (8, SW + 60, SW * 9 / 16 + 60), '0.02,0.02,0.02,1', solid=False))
sc_ctrl = gid('Screen/MediaController')
screen = base('Screen', (TX - 11, 0, SZ), (SC, SC, SC), rot='0,0,1,0', comps=[
    comp('Sandbox.WorldPanel', 'Screen/WorldPanel', PanelSize="1920,1080", RenderScale=1, LookAtCamera=False,
         HorizontalAlign="Center", VerticalAlign="Center", Lighting=False, InteractionRange=0),
    comp('Cinema.MediaController', 'Screen/MediaController', ScreenName="Theater 1"),
    comp('Cinema.ProjectorScreen', 'Screen/ProjectorScreen'),
    comp('Cinema.TheaterLighting', 'Screen/TheaterLighting'),
])
screen['Components'][1]['__guid'] = sc_ctrl
out.append(screen)
out.append(base('Theater Zone', (TX / 2, 0, H / 2), comps=[
    comp('Cinema.CinemaZone', 'Zone', Size=f"{TX},{2 * HW},{H}",
         Controller={"_type": "component", "component_id": sc_ctrl, "go": screen['__guid'], "component_type": "MediaController"})]))

# --- chairs: 6 rows x 10, aisle in the middle, facing +X (the screen)
ys = [-530, -430, -330, -230, -130, 130, 230, 330, 430, 530]
for ri, x in enumerate([350, 490, 630, 770, 910, 1050]):
    for ci, y in enumerate(ys):
        n = f'Chair {ri + 1}-{ci + 1}'
        seat = box(n + ' Seat', (0, 0, 12), (40, 40, 24), '0.5,0.05,0.1,1')
        back = box(n + ' Back', (-17, 0, 46), (8, 40, 46), '0.4,0.04,0.08,1')
        for ch in (seat, back): ch['Tags'] = 'solid'
        out.append(base(n, (x, y, 0), comps=[comp('Cinema.CinemaChair', n + '/chair')], children=[seat, back]))

# --- lights
def light(name, pos, radius, color):
    return base(name, pos, tags='room_light' if name.startswith('Theater') else '', comps=[comp('Sandbox.PointLight', name + '/l', LightColor=color, Radius=radius, Attenuation=1, Intensity=3.0, Shadows=False)])
for i, (x, y) in enumerate([(-350, -300), (-350, 300)]): out.append(light(f'Lobby Light {i + 1}', (x, y, 470), 900, '1,0.88,0.7,1'))
for i, (x, y) in enumerate([(250, -350), (250, 350), (650, -350), (650, 350), (1050, -350), (1050, 350)]):
    out.append(light(f'Theater Light {i + 1}', (x, y, 470), 900, '0.9,0.75,0.6,1'))

# --- spawn / camera in the lobby
for o in objs:
    if o['Name'] == 'Spawn Point': o['Position'] = '-400,0,12'; o['Rotation'] = '0,0,0,1'
    if o['Name'] == 'Main Camera': o['Position'] = '-650,0,300'; o['Rotation'] = '0,0.2,0,0.98'
    if o['Name'] == 'Sun':
        for c in o['Components']:
            c['Intensity'] = 0.25
            c['SkyColor'] = '0.015,0.015,0.02,1'      # indoor scene: no sky ambient, the dark theater needs to be dark
    if o['Name'] == '2D Skybox':
        o['Components'] = [c for c in o['Components'] if c['__type'] != 'Sandbox.EnvmapProbe']
        for c in o['Components']:
            if c['__type'] == 'Sandbox.SkyBox2D': c['SkyIndirectLighting'] = False
scene['GameObjects'] = objs + out
scene['Title'] = 'cinema'
scene['SceneProperties']['Metadata']['Title'] = 'cinema'
for o in scene['GameObjects']:
    if o['Name'] == 'Scene Information': o['Components'][0]['Title'] = 'cinema'
scene['__guid'] = gid('scene')
json.dump(scene, open(OUT, 'w', encoding='utf-8'), indent=2)
print('wrote', OUT, len(scene['GameObjects']), 'objects')
