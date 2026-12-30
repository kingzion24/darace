"""Turns the landmarks modelled in Blender (art/landmarks/*.glb) into what the game loads: one file for each in StreamingAssets/Landmarks, with its shape and its picture, which the game fetches when you come near; and for all the light versions together Resources/Models/landmarks_far.bytes and the picture "landmarksfar" in Surfaces.
It works like stations.py. A model wider or higher than 65 m is stored at half its size, because a point has no room for more; Kinds in Sim/Stations.cs says how large it is stored, and the map how large it stands there.
python3 tools/models/landmarks.py ; needs numpy and Pillow. It prints what to write in Kinds for W and D.
"""
import numpy as np, stations as s
# the order here is the order of the landmarks in Kinds in Sim/Stations.cs
ORDER = ['AskariMonument', 'ClockTower', 'UhuruMonument', 'StJoseph', 'AzaniaFront', 'StPeter', 'KariakooMarket', 'Stadium', 'MkapaTower', 'PspfTower', 'TpaTower', 'JubileeTowers', 'Airport', 'MillenniumTowers', 'Eaclc', 'MlimaniCity', 'OceanRoad', 'AgaKhan', 'SeaCliff', 'Slipway', 'BeachBar',
         'FerryBoat', 'FerryTerminal', 'FishMarket', 'StateHouse', 'Jnicc', 'Hyatt', 'PortTower', 'PetrolStation', 'Clinic', 'Hotel', 'OfficeTower', 'Villa',
         'OldBoma', 'CityHall', 'OldPostOffice', 'AtimanHouse', 'RitaTower', 'JohariRotana', 'HarbourView', 'ZanzibarFerry', 'NbcHouse', 'NewAfrica']
QUARTER = {'AskariMonument': 0.0, 'ClockTower': 0.25, 'UhuruMonument': 0.5, 'BeachBar': 0.75}   # these small ones share the first square of the light picture
plain, reads = s.pack, s.read; now = ''


def read(path): global now; now = path; return reads(path)
def pack(P, N, C, U, T):
    paint = 0
    if 'PetrolStation' in now: high = P[:, 1] > 3.05; paint = np.where(high & (np.abs(N[:, 1]) < 0.5), 255, 0)   # the edge of the roof over the pumps, the band of the shop and the head of the tall sign get the colour of the company
    k = 0.5 if np.abs(P).max() > 65 else 1; P = P * k; print(f'  W = {np.abs(P[:, 0]).max():.1f}, D = {np.abs(P[:, 2]).max():.1f}, high {P[:, 1].max():.1f}', end=''); return plain(P, N, C, U, T, paint)


if __name__ == '__main__': s.pack, s.read = pack, read; rest = [n for n in ORDER if n not in QUARTER]; s.build([(n, n.lower(), 1, QUARTER[n] if n in QUARTER else 1 + rest.index(n)) for n in ORDER], 'landmarks', 'landmarksfar', 8, 5, streamed=True)
