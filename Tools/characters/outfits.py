"""Wardrobe of the cast. clothes: (proxy, (top_rgb, bottom_rgb) or None to keep the asset's colours, smoothness)."""
KHAKI, OLIVE = (0.60, 0.50, 0.33), (0.22, 0.21, 0.16)
OUTFITS = {
    # player (first person arms): tan uniform shirt with long sleeves
    'harper':   dict(clothes=[('male_casualsuit01', (KHAKI, OLIVE)), ('shoes03',)], hair='ponytail01', hair_col=(0.17, 0.11, 0.07), brows='eyebrow006'),
    'ruth':     dict(clothes=[('male_casualsuit01', (KHAKI, OLIVE)), ('shoes03',)], hair='ponytail01', hair_col=(0.36, 0.24, 0.16), brows='eyebrow006', keep_hat=True),
    'reyes':    dict(clothes=[('male_casualsuit01', ((0.58, 0.48, 0.32), OLIVE)), ('shoes03',)], hair='short01', hair_col=(0.06, 0.05, 0.04), brows='eyebrow002', keep_hat=True, beard=0.35, beard_col=(0.08, 0.06, 0.05)),
    'hank':     dict(clothes=[('male_casualsuit01', ((0.80, 0.78, 0.72), (0.12, 0.12, 0.14))), ('shoes01',)], hair='short02', hair_col=(0.30, 0.26, 0.22), brows='eyebrow002', beard=0.8),
    'caleb':    dict(clothes=[('male_casualsuit06', ((0.55, 0.22, 0.18), None)), ('shoes05',)], hair='short02', hair_col=(0.42, 0.30, 0.18), brows='eyebrow001'),
    'tommy':    dict(clothes=[('male_casualsuit04', ((0.28, 0.40, 0.55), None)), ('shoes06',)], hair='short02', hair_col=(0.68, 0.52, 0.28), brows='eyebrow001'),
    'eli':      dict(clothes=[('male_casualsuit05', ((0.25, 0.24, 0.20), (0.20, 0.19, 0.17))), ('shoes01',)], hair='short02', hair_col=(0.55, 0.53, 0.50), brows='eyebrow002', keep_hat=True, beard=0.5),
    'dorothy':  dict(clothes=[('female_elegantsuit01', ((0.55, 0.32, 0.36), (0.28, 0.26, 0.28))), ('shoes03',)], hair='bob02', hair_col=(0.62, 0.60, 0.57), brows='eyebrow008'),
    'gene':     dict(clothes=[('male_elegantsuit01', None), ('shoes03',)], hair='short02', hair_col=(0.55, 0.53, 0.52), brows='eyebrow002'),
    'joe':      dict(clothes=[('male_worksuit01', None), ('shoes01',)], hair='short02', hair_col=(0.35, 0.30, 0.25), brows='eyebrow002', keep_hat=True, beard=0.7),
    'abernathy':dict(clothes=[('female_elegantsuit01', ((0.42, 0.30, 0.44), (0.24, 0.22, 0.27))), ('shoes03',)], hair='bob02', hair_col=(0.82, 0.80, 0.78), brows='eyebrow008'),
    'ray':      dict(clothes=[('male_worksuit01', ((0.62, 0.60, 0.55), (0.22, 0.30, 0.42))), ('shoes02',)], hair='short01', hair_col=(0.05, 0.04, 0.04), brows='eyebrow002', keep_hat=True, beard=0.4, beard_col=(0.04, 0.03, 0.03)),
    'martha':   dict(clothes=[('female_elegantsuit01', ((0.36, 0.46, 0.60), (0.26, 0.26, 0.30))), ('shoes03',)], hair='long01', hair_col=(0.30, 0.19, 0.11), brows='eyebrow006'),
    'bud':      dict(clothes=[('male_casualsuit03', None), ('shoes01',)], hair='short02', hair_col=(0.30, 0.22, 0.15), brows='eyebrow002', keep_hat=True, beard=0.6),
    'lucy':     dict(clothes=[('female_casualsuit01', ((0.72, 0.62, 0.34), None)), ('shoes05',)], hair='long01', hair_col=(0.72, 0.56, 0.30), brows='eyebrow006'),
    'nora':     dict(clothes=[('female_elegantsuit01', ((0.30, 0.45, 0.35), (0.22, 0.22, 0.24))), ('shoes03',)], hair='ponytail01', hair_col=(0.45, 0.32, 0.22), brows='eyebrow006'),
    'walter':   dict(clothes=[('male_casualsuit05', ((0.24, 0.32, 0.22), None)), ('shoes01',)], hair='short02', hair_col=(0.40, 0.30, 0.20), brows='eyebrow002', keep_hat=True, beard=0.5),
    'crane':    dict(clothes=[('male_casualsuit05', ((0.20, 0.22, 0.19), (0.18, 0.17, 0.15))), ('shoes03',)], hair='short02', hair_col=(0.70, 0.68, 0.66), brows='eyebrow002', beard=0.9, beard_col=(0.62, 0.60, 0.58)),
    'pruitt':   dict(clothes=[('male_casualsuit03', None), ('shoes02',)], hair='short02', hair_col=(0.50, 0.36, 0.22), brows='eyebrow002', keep_hat=True, beard=0.6),
    'lyle':     dict(clothes=[('male_casualsuit05', ((0.34, 0.21, 0.12), (0.16, 0.16, 0.18))), ('shoes03',)], hair='short01', hair_col=(0.20, 0.15, 0.10), brows='eyebrow002', keep_hat=True, beard=0.7),
    'thug0':    dict(clothes=[('male_casualsuit05', ((0.12, 0.12, 0.13), None)), ('shoes02',)], hair='short01', hair_col=(0.15, 0.12, 0.10), brows='eyebrow002', keep_hat=True, beard=0.6),
    'thug1':    dict(clothes=[('male_casualsuit06', ((0.30, 0.32, 0.26), None)), ('shoes05',)], hair='short01', hair_col=(0.06, 0.05, 0.04), brows='eyebrow002', beard=0.3, beard_col=(0.04, 0.03, 0.03)),
    'thug2':    dict(clothes=[('male_casualsuit03', ((0.30, 0.28, 0.22), None)), ('shoes01',)], hair='short02', hair_col=(0.35, 0.25, 0.15), brows='eyebrow002', keep_hat=True, beard=0.7),
}
# MakeHuman skin + target cheek colour (the character's established complexion)
SKIN = {
    'harper': ('young_caucasian_female', (0.76, 0.60, 0.50)), 'ruth': ('middleage_caucasian_female', (0.73, 0.57, 0.47)),
    'reyes': ('middleage_caucasian_male', (0.61, 0.43, 0.33)), 'hank': ('middleage_caucasian_male', (0.70, 0.52, 0.42)),
    'caleb': ('young_caucasian_male', (0.78, 0.62, 0.51)), 'tommy': ('young_caucasian_male', (0.80, 0.65, 0.55)),
    'eli': ('old_caucasian_male', (0.71, 0.55, 0.45)), 'dorothy': ('old_caucasian_female', (0.79, 0.65, 0.56)),
    'gene': ('old_caucasian_male', (0.74, 0.59, 0.50)), 'joe': ('middleage_caucasian_male', (0.70, 0.53, 0.41)),
    'abernathy': ('old_caucasian_female', (0.83, 0.69, 0.62)), 'ray': ('middleage_african_male', (0.47, 0.32, 0.23)),
    'martha': ('middleage_caucasian_female', (0.75, 0.60, 0.50)), 'bud': ('middleage_caucasian_male', (0.74, 0.54, 0.44)),
    'lucy': ('young_caucasian_female', (0.77, 0.63, 0.53)), 'nora': ('young_caucasian_female2', (0.78, 0.62, 0.53)),
    'walter': ('middleage_caucasian_male', (0.72, 0.52, 0.41)), 'crane': ('old_caucasian_male', (0.70, 0.56, 0.48)),
    'pruitt': ('young_caucasian_male2', (0.75, 0.56, 0.46)), 'lyle': ('middleage_caucasian_male', (0.73, 0.56, 0.45)),
    'thug0': ('young_caucasian_male', (0.72, 0.55, 0.44)), 'thug1': ('young_african_male', (0.45, 0.30, 0.22)),
    'thug2': ('middleage_caucasian_male', (0.75, 0.59, 0.48)),
}
# ---- chapter 2 cast: new people built on bodies that had no story role (base = source TLCC body)
OUTFITS.update({
    'earl':   dict(base='poss1', eyes='eye_brown', clothes=[('male_casualsuit02', ((0.42, 0.36, 0.30), None)), ('shoes01',)], hair='short02', hair_col=(0.28, 0.20, 0.13), brows='eyebrow002', beard=0.5),
    'june':   dict(base='poss2', eyes='eye_green', clothes=[('female_casualsuit01', ((0.52, 0.40, 0.46), None)), ('shoes05',)], hair='braid01', hair_col=(0.20, 0.13, 0.08), brows='eyebrow006'),
    'amos':   dict(base='gunner', eyes='eye_blue', clothes=[('male_casualsuit05', ((0.30, 0.26, 0.16), (0.24, 0.22, 0.17))), ('shoes02',)], hair='short02', hair_col=(0.45, 0.42, 0.38), brows='eyebrow002', beard=0.95, beard_col=(0.40, 0.37, 0.33)),
    'vernon': dict(base='poss0', eyes='eye_blue', clothes=[('male_elegantsuit01', None), ('shoes03',)], hair='short04', hair_col=(0.32, 0.30, 0.28), brows='eyebrow002'),
    'otis':   dict(base='thug2', clothes=[('male_worksuit01', ((0.70, 0.66, 0.58), (0.40, 0.33, 0.24))), ('shoes01',)], hair='short02', hair_col=(0.72, 0.70, 0.68), brows='eyebrow002', beard=0.7, beard_col=(0.66, 0.64, 0.62)),
    'wade':   dict(base='thug1', clothes=[('male_casualsuit04', ((0.55, 0.20, 0.16), None)), ('shoes05',)], hair='short01', hair_col=(0.05, 0.04, 0.04), brows='eyebrow002'),
    'cody':   dict(base='thug0', clothes=[('male_casualsuit03', None), ('shoes02',)], hair='short02', hair_col=(0.55, 0.40, 0.22), brows='eyebrow002', beard=0.4),
})
SKIN.update({
    'earl': ('middleage_caucasian_male', (0.72, 0.55, 0.45)), 'june': ('middleage_caucasian_female', (0.78, 0.62, 0.52)),
    'amos': ('old_caucasian_male', (0.66, 0.50, 0.40)), 'vernon': ('middleage_caucasian_male', (0.76, 0.60, 0.52)),
    'otis': ('old_caucasian_male', (0.70, 0.54, 0.44)), 'wade': ('young_african_male', (0.42, 0.29, 0.21)),
    'cody': ('young_caucasian_male2', (0.76, 0.58, 0.47)),
})
