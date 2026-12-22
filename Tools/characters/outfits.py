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
# ---- chapter 3 cast (Ashford): new people on existing bodies, each with its own skin, hair, clothes and colours
UNIFORM_ASH = ((0.46, 0.50, 0.56), (0.20, 0.22, 0.26))   # Ashford PD: slate blue shirt, dark trousers
OUTFITS.update({
    'voss':   dict(base='reyes', eyes='eye_blue', clothes=[('male_elegantsuit01', ((0.20, 0.21, 0.24), (0.17, 0.17, 0.19))), ('shoes03',), ('fedora01', ((0.26, 0.24, 0.22), None))], hair='short04', hair_col=(0.62, 0.60, 0.58), brows='eyebrow003', beard=0.25, beard_col=(0.60, 0.58, 0.56)),
    'mercer': dict(base='walter', eyes='eye_brown', clothes=[('male_casualsuit01', UNIFORM_ASH), ('shoes03',)], hair='short02', hair_col=(0.50, 0.46, 0.42), brows='eyebrow004', keep_hat=True, beard=0.55, beard_col=(0.45, 0.40, 0.36)),
    'okafor': dict(base='martha', eyes='eye_dark', clothes=[('female_elegantsuit01', ((0.22, 0.27, 0.38), (0.17, 0.17, 0.20))), ('shoes03',)], hair='bob01', hair_col=(0.05, 0.04, 0.04), brows='eyebrow009'),
    'ortega': dict(base='pruitt', eyes='eye_dark', clothes=[('male_casualsuit01', UNIFORM_ASH), ('shoes02',)], hair='short03', hair_col=(0.05, 0.04, 0.03), brows='eyebrow005', beard=0.15, beard_col=(0.05, 0.04, 0.03)),
    'reed':   dict(base='poss3', eyes='eye_green', clothes=[('male_casualsuit02', ((0.62, 0.68, 0.76), (0.30, 0.30, 0.33))), ('shoes01',)], hair='short03', hair_col=(0.38, 0.27, 0.17), brows='eyebrow001'),
    'ellen':  dict(base='lucy', eyes='eye_brown', clothes=[('female_casualsuit02', ((0.50, 0.44, 0.60), None)), ('shoes05',)], hair='bob02', hair_col=(0.45, 0.19, 0.09), brows='eyebrow007'),
    'doyle':  dict(base='hank', eyes='eye_blue', clothes=[('male_worksuit01', ((0.28, 0.36, 0.50), (0.22, 0.24, 0.30))), ('shoes01',)], hair='short01', hair_col=(0.44, 0.22, 0.11), brows='eyebrow010', beard=0.85, beard_col=(0.46, 0.24, 0.12)),
    'rosa':   dict(base='nora', eyes='eye_dark', clothes=[('female_casualsuit01', ((0.32, 0.36, 0.30), None)), ('shoes05',)], hair='braid01', hair_col=(0.05, 0.04, 0.04), brows='eyebrow008'),
    'brandt': dict(base='lyle', eyes='eye_blue', clothes=[('male_casualsuit05', ((0.19, 0.21, 0.17), (0.15, 0.15, 0.14))), ('shoes02',)], hair='short01', hair_col=(0.66, 0.58, 0.42), brows='eyebrow011'),
    'sal':    dict(base='ray', eyes='eye_brown', clothes=[('male_casualsuit01', ((0.90, 0.90, 0.88), (0.15, 0.15, 0.17))), ('shoes01',)], hair='short02', hair_col=(0.30, 0.29, 0.28), brows='eyebrow012', beard=0.45, beard_col=(0.25, 0.24, 0.23)),
    'gus':    dict(base='joe', eyes='eye_dark', clothes=[('male_worksuit01', ((0.45, 0.30, 0.18), (0.36, 0.25, 0.16))), ('shoes02',)], hair='short01', hair_col=(0.08, 0.07, 0.06), brows='eyebrow002', keep_hat=True, beard=0.3, beard_col=(0.30, 0.29, 0.28)),
    'henry':  dict(base='eli', eyes='eye_dark', clothes=[('male_casualsuit04', ((0.40, 0.45, 0.38), None)), ('shoes03',)], hair='short02', hair_col=(0.62, 0.62, 0.62), brows='eyebrow003'),
    'peggy':  dict(base='ruth', eyes='eye_brown', clothes=[('female_elegantsuit01', ((0.70, 0.42, 0.30), (0.30, 0.28, 0.26))), ('shoes03',)], hair='afro01', hair_col=(0.52, 0.50, 0.48), brows='eyebrow008'),
    'danny':  dict(base='tommy', eyes='eye_brown', clothes=[('male_casualsuit06', ((0.20, 0.34, 0.30), None)), ('shoes06',)], hair='short03', hair_col=(0.06, 0.05, 0.05), brows='eyebrow001'),
    'paul':   dict(base='poss1', eyes='eye_blue', clothes=[('male_casualsuit06', ((0.72, 0.40, 0.12), None)), ('shoes02',)], hair='short03', hair_col=(0.70, 0.56, 0.30), brows='eyebrow001', beard=0.35, beard_col=(0.60, 0.46, 0.25)),
    'guard0': dict(base='thug0', eyes='eye_dark', clothes=[('male_casualsuit05', ((0.13, 0.13, 0.15), (0.11, 0.11, 0.12))), ('shoes02',)], hair='short01', hair_col=(0.05, 0.04, 0.04), brows='eyebrow002'),
    'guard1': dict(base='thug2', eyes='eye_blue', clothes=[('male_casualsuit06', ((0.20, 0.22, 0.24), None)), ('shoes02',)], hair='short04', hair_col=(0.45, 0.43, 0.41), brows='eyebrow004', beard=0.5, beard_col=(0.40, 0.38, 0.36)),
    'ash_m0': dict(base='gene', eyes='eye_dark', clothes=[('male_casualsuit03', ((0.55, 0.48, 0.36), None)), ('shoes01',)], hair='short02', hair_col=(0.55, 0.54, 0.52), brows='eyebrow002'),
    'ash_m1': dict(base='bud', eyes='eye_green', clothes=[('male_worksuit01', ((0.55, 0.52, 0.32), (0.26, 0.28, 0.33))), ('shoes01',)], hair='short03', hair_col=(0.30, 0.22, 0.14), brows='eyebrow005', keep_hat=True, beard=0.5),
    'ash_f0': dict(base='lucy', eyes='eye_dark', clothes=[('female_sportsuit01', ((0.62, 0.30, 0.34), None)), ('shoes05',)], hair='ponytail01', hair_col=(0.05, 0.04, 0.04), brows='eyebrow009'),
    'ash_f1': dict(base='abernathy', eyes='eye_blue', clothes=[('female_casualsuit02', ((0.40, 0.50, 0.40), None)), ('shoes03',)], hair='bob01', hair_col=(0.85, 0.84, 0.82), brows='eyebrow008'),
})
SKIN.update({
    'voss': ('middleage_caucasian_male', (0.80, 0.66, 0.58)), 'mercer': ('old_caucasian_male', (0.74, 0.56, 0.46)),
    'okafor': ('middleage_african_female', (0.43, 0.30, 0.22)), 'ortega': ('young_caucasian_male2', (0.63, 0.46, 0.34)),
    'reed': ('middleage_caucasian_male', (0.79, 0.63, 0.53)), 'ellen': ('middleage_caucasian_female', (0.81, 0.65, 0.56)),
    'doyle': ('middleage_caucasian_male', (0.82, 0.60, 0.50)), 'rosa': ('young_caucasian_female2', (0.66, 0.48, 0.36)),
    'brandt': ('middleage_caucasian_male', (0.74, 0.58, 0.48)), 'sal': ('old_caucasian_male', (0.73, 0.56, 0.45)),
    'gus': ('middleage_african_male', (0.40, 0.28, 0.20)), 'henry': ('old_asian_male', (0.78, 0.64, 0.50)),
    'peggy': ('old_african_female', (0.48, 0.34, 0.25)), 'danny': ('young_asian_male', (0.80, 0.66, 0.52)),
    'paul': ('young_caucasian_male', (0.80, 0.64, 0.54)), 'guard0': ('middleage_african_male', (0.40, 0.28, 0.20)),
    'guard1': ('middleage_caucasian_male', (0.76, 0.60, 0.50)), 'ash_m0': ('old_african_male', (0.42, 0.30, 0.22)),
    'ash_m1': ('middleage_caucasian_male', (0.74, 0.56, 0.46)), 'ash_f0': ('young_african_female', (0.44, 0.31, 0.23)),
    'ash_f1': ('old_caucasian_female', (0.82, 0.68, 0.60)),
})
OUTFITS.update({
    'ash_m2': dict(base='poss0', eyes='eye_dark', clothes=[('male_casualsuit04', ((0.26, 0.36, 0.56), None)), ('shoes06',)], hair='afro01', hair_col=(0.06, 0.05, 0.04), brows='eyebrow002', beard=0.2, beard_col=(0.05, 0.04, 0.03)),
    'ash_f2': dict(base='dorothy', eyes='eye_dark', clothes=[('female_elegantsuit01', ((0.30, 0.46, 0.40), (0.24, 0.24, 0.26))), ('shoes03',)], hair='bob02', hair_col=(0.20, 0.19, 0.19), brows='eyebrow009'),
    'pike':   dict(base='crane', eyes='eye_brown', clothes=[('male_elegantsuit01', ((0.12, 0.12, 0.13), (0.12, 0.12, 0.13))), ('shoes03',)], hair='short02', hair_col=(0.80, 0.79, 0.77), brows='eyebrow004', beard=0.6, beard_col=(0.78, 0.77, 0.75)),
})
SKIN.update({'ash_m2': ('young_african_male', (0.42, 0.29, 0.21)), 'ash_f2': ('old_asian_female', (0.80, 0.66, 0.54)), 'pike': ('old_african_male', (0.42, 0.30, 0.22))})
# ---- Ashford townsfolk with jobs (Etapa 8): they replace the static Mint figures and walk real routines
DENIM, NAVY = (0.26, 0.34, 0.48), (0.22, 0.28, 0.42)
OUTFITS.update({
    'ash_farmer':  dict(base='hank', eyes='eye_blue', clothes=[('male_worksuit01', (DENIM, DENIM)), ('shoes01',)], hair='short02', hair_col=(0.48, 0.40, 0.30), brows='eyebrow004', keep_hat=True, beard=0.45, beard_col=(0.44, 0.38, 0.30)),
    'ash_farmwife':dict(base='martha', eyes='eye_green', clothes=[('female_casualsuit01', ((0.56, 0.24, 0.20), None)), ('shoes05',)], hair='braid01', hair_col=(0.52, 0.36, 0.20), brows='eyebrow006'),
    'ash_butcher': dict(base='thug2', eyes='eye_brown', clothes=[('male_casualsuit02', ((0.95, 0.94, 0.90), (0.22, 0.22, 0.24))), ('shoes01',)], hair='short01', hair_col=(0.10, 0.08, 0.07), brows='eyebrow002', beard=0.85, beard_col=(0.10, 0.08, 0.07)),
    'ash_carpenter': dict(base='lyle', eyes='eye_blue', clothes=[('male_worksuit01', ((0.60, 0.46, 0.28), (0.42, 0.32, 0.20))), ('shoes02',)], hair='short02', hair_col=(0.30, 0.22, 0.14), brows='eyebrow002', keep_hat=True, beard=0.6, beard_col=(0.28, 0.20, 0.13)),
    'ash_guard':   dict(base='poss3', eyes='eye_dark', clothes=[('male_casualsuit01', (NAVY, (0.12, 0.13, 0.16))), ('shoes03',)], hair='short01', hair_col=(0.06, 0.05, 0.04), brows='eyebrow005'),
    'ash_guardf':  dict(base='nora', eyes='eye_dark', clothes=[('female_casualsuit01', (NAVY, None)), ('shoes03',)], hair='bob01', hair_col=(0.08, 0.06, 0.05), brows='eyebrow009'),
    'ash_clerk':   dict(base='caleb', eyes='eye_brown', clothes=[('male_elegantsuit01', ((0.40, 0.42, 0.46), (0.28, 0.29, 0.32))), ('shoes03',)], hair='short03', hair_col=(0.20, 0.14, 0.09), brows='eyebrow001'),
    'ash_traveler':dict(base='lucy', eyes='eye_brown', clothes=[('female_elegantsuit01', ((0.68, 0.58, 0.42), (0.22, 0.24, 0.32))), ('shoes03',)], hair='long01', hair_col=(0.10, 0.07, 0.05), brows='eyebrow007'),
    'ash_postman': dict(base='tommy', eyes='eye_green', clothes=[('male_casualsuit02', ((0.58, 0.66, 0.76), (0.18, 0.22, 0.34))), ('shoes06',)], hair='short02', hair_col=(0.60, 0.44, 0.24), brows='eyebrow001'),
})
SKIN.update({
    'ash_farmer': ('old_caucasian_male', (0.78, 0.58, 0.46)), 'ash_farmwife': ('middleage_caucasian_female', (0.80, 0.64, 0.54)),
    'ash_butcher': ('middleage_caucasian_male', (0.78, 0.58, 0.48)), 'ash_carpenter': ('middleage_caucasian_male', (0.74, 0.56, 0.45)),
    'ash_guard': ('young_african_male', (0.43, 0.30, 0.22)), 'ash_guardf': ('middleage_african_female', (0.46, 0.32, 0.24)),
    'ash_clerk': ('young_asian_male', (0.80, 0.66, 0.52)), 'ash_traveler': ('young_caucasian_female2', (0.70, 0.52, 0.40)),
    'ash_postman': ('young_caucasian_male2', (0.78, 0.60, 0.50)),
})

# ---- Fase 3 (M1): Vila da Encruzilhada. Irene Haskell, cook at the Lanchonete Encruzilhada (Vale do Cedro)
OUTFITS.update({
    'vale_cook': dict(base='martha', eyes='eye_brown', clothes=[('female_casualsuit01', ((0.84, 0.82, 0.76), None)), ('shoes05',)], hair='ponytail01', hair_col=(0.20, 0.14, 0.10), brows='eyebrow006'),
})
SKIN.update({'vale_cook': ('middleage_asian_female', (0.80, 0.66, 0.54))})
# Fase 3, Condado Vivo: Ashford residents that used to share a model, the Lanchonete Rota 9 cooks and the valley staff
OUTFITS.update({
    'ash_m3':        dict(base='gunner', eyes='eye_blue', clothes=[('male_casualsuit02', ((0.46, 0.52, 0.40), (0.26, 0.24, 0.22))), ('shoes01',)], hair='short04', hair_col=(0.58, 0.56, 0.54), brows='eyebrow002', beard=0.3, beard_col=(0.52, 0.50, 0.48)),
    'ash_m4':        dict(base='thug1', eyes='eye_dark', clothes=[('male_casualsuit06', ((0.62, 0.58, 0.50), None)), ('shoes03',)], hair='short01', hair_col=(0.05, 0.04, 0.04), brows='eyebrow005'),
    'ash_f3':        dict(base='poss2', eyes='eye_green', clothes=[('female_casualsuit02', ((0.58, 0.30, 0.32), None)), ('shoes05',)], hair='long01', hair_col=(0.24, 0.15, 0.09), brows='eyebrow007'),
    'ash_f4':        dict(base='nora', eyes='eye_blue', clothes=[('female_elegantsuit01', ((0.50, 0.48, 0.62), (0.26, 0.25, 0.28))), ('shoes03',)], hair='bob02', hair_col=(0.78, 0.72, 0.60), brows='eyebrow008'),
    'ash_cook':      dict(base='ruth', eyes='eye_brown', clothes=[('female_casualsuit01', ((0.90, 0.88, 0.84), None)), ('shoes05',)], hair='ponytail01', hair_col=(0.38, 0.16, 0.08), brows='eyebrow006'),
    'ash_cook2':     dict(base='thug0', eyes='eye_blue', clothes=[('male_casualsuit01', ((0.86, 0.86, 0.83), (0.18, 0.18, 0.20))), ('shoes01',)], hair='short02', hair_col=(0.36, 0.25, 0.15), brows='eyebrow001', beard=0.3, beard_col=(0.32, 0.22, 0.13)),
    'vale_mechanic': dict(base='walter', eyes='eye_blue', clothes=[('male_worksuit01', ((0.30, 0.36, 0.44), (0.28, 0.32, 0.40))), ('shoes02',)], hair='short02', hair_col=(0.62, 0.60, 0.58), brows='eyebrow004', keep_hat=True, beard=0.85, beard_col=(0.60, 0.58, 0.56)),
    'vale_clerk':    dict(base='pruitt', eyes='eye_dark', clothes=[('male_casualsuit04', ((0.20, 0.30, 0.52), None)), ('shoes03',)], hair='short01', hair_col=(0.06, 0.05, 0.04), brows='eyebrow002', beard=0.2, beard_col=(0.06, 0.05, 0.04)),
    'vale_clerk2':   dict(base='poss1', eyes='eye_brown', clothes=[('male_casualsuit06', ((0.50, 0.22, 0.18), None)), ('shoes06',)], hair='short03', hair_col=(0.07, 0.05, 0.04), brows='eyebrow005'),
    'vale_grocer':   dict(base='abernathy', eyes='eye_green', clothes=[('female_casualsuit02', ((0.36, 0.42, 0.54), None)), ('shoes03',)], hair='bob01', hair_col=(0.70, 0.68, 0.66), brows='eyebrow008'),
})
SKIN.update({
    'ash_m3': ('middleage_caucasian_male', (0.76, 0.60, 0.50)), 'ash_m4': ('middleage_african_male', (0.40, 0.28, 0.20)),
    'ash_f3': ('young_caucasian_female', (0.80, 0.64, 0.54)), 'ash_f4': ('old_caucasian_female', (0.84, 0.70, 0.62)),
    'ash_cook': ('middleage_african_female', (0.46, 0.32, 0.24)), 'ash_cook2': ('young_caucasian_male', (0.80, 0.62, 0.52)),
    'vale_mechanic': ('old_caucasian_male', (0.74, 0.56, 0.46)), 'vale_clerk': ('middleage_african_male', (0.38, 0.27, 0.20)),
    'vale_clerk2': ('young_asian_male', (0.74, 0.58, 0.44)), 'vale_grocer': ('old_caucasian_female', (0.82, 0.66, 0.58)),
})

# ---- NPC Realism Overhaul: Harper is a man in his early forties (the voice cast and the story say so); the old
# entry gave him a young woman's skin and a ponytail
OUTFITS['harper'] = dict(clothes=[('male_casualsuit01', (KHAKI, OLIVE)), ('shoes03',)], hair='short02', hair_col=(0.16, 0.11, 0.07),
                         brows='eyebrow005', brow_col=(0.14, 0.10, 0.07), beard=0.42, beard_col=(0.13, 0.09, 0.06))
SKIN['harper'] = ('middleage_caucasian_male', (0.74, 0.56, 0.45))

# ---- face and head shape: MakeHuman CC0 targets (shape.resolve names). Leads are sculpted by hand; everyone else
# gets a stable, seeded mix so no two people in the county share a face (and the bodies that several characters
# share stop looking like twins). Small values on purpose: these stack on bodies that already differ.
FACE = {
    'harper': {'head/head-rectangular': 0.45, 'chin/chin-prominent': 0.35, 'chin/chin-width': 0.30, 'cheek/*-cheek-bones': 0.35,
               'cheek/*-cheek-volume': -0.25, 'nose/nose-hump': 0.35, 'nose/nose-scale-vert': 0.20, 'nose/nose-point-width': -0.15,
               'mouth/mouth-lowerlip-volume': -0.15, 'mouth/mouth-upperlip-volume': -0.20, 'eyebrows/eyebrows-angle': -0.25,
               'eyes/*-eye-bag': 0.40, 'head/head-age': 0.30, 'forehead/forehead-temple': -0.20, 'neck/neck-scale-horiz': 0.20},
    'ruth':   {'head/head-oval': 0.40, 'cheek/*-cheek-bones': 0.30, 'chin/chin-height': 0.15, 'nose/nose-scale-vert': 0.15,
               'nose/nose-greek': 0.25, 'nose/nose-point-width': 0.10, 'mouth/mouth-angles': -0.20, 'mouth/mouth-scale-horiz': -0.10,
               'eyes/*-eye-bag': 0.35, 'head/head-age': 0.40, 'mouth/mouth-laugh-lines': 0.35, 'neck/neck-double': 0.10},
}
_SHAPES = ['head/head-oval', 'head/head-square', 'head/head-round', 'head/head-rectangular', 'head/head-triangular',
           'head/head-diamond', 'head/head-invertedtriangular']
_SLIDERS = ['nose/nose-hump', 'nose/nose-scale-horiz', 'nose/nose-scale-vert', 'nose/nose-point-width', 'nose/nose-flaring',
            'nose/nose-curve', 'nose/nose-greek', 'nose/nose-nostrils-width', 'nose/nose-volume', 'nose/nose-point',
            'chin/chin-prominent', 'chin/chin-width', 'chin/chin-height', 'chin/chin-bones', 'chin/chin-cleft',
            'mouth/mouth-scale-horiz', 'mouth/mouth-lowerlip-volume', 'mouth/mouth-upperlip-volume', 'mouth/mouth-angles',
            'mouth/mouth-cupidsbow', 'cheek/*-cheek-bones', 'cheek/*-cheek-volume', 'cheek/*-cheek-inner',
            'ears/*-ear-scale', 'ears/*-ear-flap', 'ears/*-ear-lobe', 'eyebrows/eyebrows-angle', 'forehead/forehead-temple',
            'forehead/forehead-scale-vert', 'head/head-fat', 'neck/neck-scale-horiz']

def face_spec(cid):
    """Hand-made face for the leads, otherwise a seeded one from the character id, the skin's sex and age."""
    import hashlib, random
    if cid in FACE: return FACE[cid]
    skin = SKIN.get(cid, ('young_caucasian_male',))[0]
    male = '_male' in skin; age = 'old' if skin.startswith('old') else 'mid' if skin.startswith('middle') else 'young'
    rnd = random.Random(int(hashlib.md5(cid.encode()).hexdigest()[:8], 16))
    s = {rnd.choice(_SHAPES): rnd.uniform(0.25, 0.6)}
    for name in rnd.sample(_SLIDERS, 13):
        s[name] = max(-0.6, min(0.6, rnd.gauss(0, 0.32)))
    if male:
        s['chin/chin-prominent'] = s.get('chin/chin-prominent', 0) + 0.15; s['chin/chin-width'] = s.get('chin/chin-width', 0) + 0.1
    else:
        s['chin/chin-width'] = s.get('chin/chin-width', 0) - 0.1; s['mouth/mouth-lowerlip-volume'] = s.get('mouth/mouth-lowerlip-volume', 0) + 0.1
    s['head/head-age'] = {'young': -0.05, 'mid': 0.3, 'old': 0.65}[age] + rnd.uniform(-0.1, 0.1)
    if age != 'young': s['eyes/*-eye-bag'] = 0.25 + (0.25 if age == 'old' else 0) + rnd.uniform(0, 0.15)
    if age == 'old': s['neck/neck-double'] = rnd.uniform(0, 0.4); s['mouth/mouth-laugh-lines'] = rnd.uniform(0.2, 0.5)
    return s

# ---- body: anatomy per character (MakeHuman CC0 targets, same resolver). Macro deltas move a body from the average
# towards more muscle / more weight; measure/torso/arms targets shape the silhouette. '_height' (m) and '_head' (scale)
# fix the proportions: Harper was 1.91 m with a small head (8.3 heads tall, mannequin-like) and his eyes 15 cm above
# the first-person camera (1.65 m).
def _macro(sex, muscle=0.0, weight=0.0, age='young'):
    base = 'macrodetails/universal-%s-%s-averagemuscle-averageweight' % (sex, age)
    s = {}
    if muscle: s['macrodetails/universal-%s-%s-%smuscle-averageweight' % (sex, age, 'max' if muscle > 0 else 'min')] = abs(muscle); s[base] = s.get(base, 0) - abs(muscle)
    if weight: s['macrodetails/universal-%s-%s-averagemuscle-%sweight' % (sex, age, 'max' if weight > 0 else 'min')] = abs(weight); s[base] = s.get(base, 0) - abs(weight)
    return s

BODY = {
    'harper': dict(_macro('male', muscle=0.35, weight=0.18), **{
        '_height': 1.81, '_head': 1.10,
        'measure/measure-shoulder-dist': 0.30, 'torso/torso-vshape': 0.25, 'torso/torso-muscle-pectoral': 0.30,
        'torso/torso-muscle-dorsi': 0.30, 'torso/torso-scale-depth': 0.15, 'measure/measure-neck-circ': 0.40,
        'armslegs/*-upperarm-muscle': 0.35, 'armslegs/*-lowerarm-muscle': 0.35, 'armslegs/*-upperarm-shoulder-muscle': 0.30,
        'armslegs/*-hand-scale': 0.30, 'armslegs/*-hand-fingers-diameter': 0.30,
        'armslegs/*-upperleg-muscle': 0.25, 'armslegs/*-lowerleg-muscle': 0.30, 'stomach/stomach-pregnant': 0.10,
        'hip/hip-scale-horiz': -0.10, 'buttocks/buttocks-volume': 0.10}),
    'ruth': dict(_macro('female', muscle=0.10, weight=0.25), **{
        'stomach/stomach-pregnant': 0.10, 'hip/hip-scale-horiz': 0.12, 'buttocks/buttocks-volume': 0.15,
        'measure/measure-shoulder-dist': 0.10, 'armslegs/*-upperarm-fat': 0.20, 'armslegs/*-hand-scale': 0.15,
        'measure/measure-neck-circ': 0.15, 'torso/torso-scale-depth': 0.10}),
    'hank': dict(_macro('male', muscle=0.20, weight=0.55), **{
        'stomach/stomach-pregnant': 0.35, 'neck/neck-double': 0.30, 'torso/torso-scale-depth': 0.25,
        'armslegs/*-upperarm-fat': 0.30, 'armslegs/*-lowerarm-fat': 0.20, 'measure/measure-neck-circ': 0.45,
        'armslegs/*-hand-scale': 0.30, 'armslegs/*-hand-fingers-diameter': 0.40, 'measure/measure-shoulder-dist': 0.15}),
}

def body_spec(cid):
    return BODY.get(cid, {})
