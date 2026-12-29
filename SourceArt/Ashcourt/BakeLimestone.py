"""Bake linear, repeating RGBA8 limestone. No source images or external data.
Run python -B BakeLimestone.py with NumPy. The first row is texture v=0.
RG = tangent normal xy (signed range +/- 1), B = mineral content,
A = wear (light calcite < 0.5 < erosion). One repeat spans about 1.85 m.
"""
from pathlib import Path
from hashlib import sha256
import numpy as np

N = 1024
rng = np.random.Generator(np.random.PCG64(621187))
fy = 2 * np.pi * np.fft.fftfreq(N)[:, None]
fx = 2 * np.pi * np.fft.rfftfreq(N)[None, :]


def unit(z):
    return (z - z.mean()) / z.std()


def field(x, y=None):
    # Analytic Gaussian correlation on a torus avoids lattice and border seams.
    spectrum = np.fft.rfft2(rng.standard_normal((N, N)))
    kernel = np.exp(-.5 * ((x * fx)**2 + ((y or x) * fy)**2))
    return unit(np.fft.irfft2(spectrum * kernel))


def gate(z, low, high):
    t = np.clip((z - low) / (high - low), 0., 1.)
    return t*t*(3 - 2*t)


def remap(x, y):
    ix, iy = np.floor(x).astype(int), np.floor(y).astype(int)
    u, v = x - ix, y - iy
    def sample(z):
        def row(j):
            return (1-u)*z[j % N, ix % N] + u*z[j % N, (ix+1) % N]
        return (1-v)*row(iy) + v*row(iy+1)
    return sample


def bake():
    # Interrupted sediment lenses. Perturb the bedding at several scales
    # before exposing isolated lighter and darker portions of the same bed.
    y, x = np.ogrid[:N, :N]
    warp = remap(x + 22*field(66) + 4.1*field(12) + .8*field(2),
                 y + 31*field(82) + 4*field(18) + .85*field(4))
    fabric = warp(.78*field(71, 15) + .51*field(29, 6) + .34*field(12, 2.4))
    clay = warp(field(36))
    grit = field(1.1)
    dust = field(.36)
    clasts = .72*field(6.8) + .54*field(2.7) + .34*grit
    lenses = np.tanh(1.48*fabric + .27*clasts)
    exposed = gate(.85*field(69) + .5*clay + .23*clasts, -.68, 1.)
    mineral = (.29*field(83) + .48*clay + .32*warp(field(14)) +
               (.28 + .98*exposed)*lenses + .32*clasts + .17*dust)
    mineral = .5 + .49*np.tanh(.53*unit(mineral))

    # Soft raised calcite grains and solution cavities occur in colonies.
    # A low ledge around each eroded pocket breaks up under fine abrasion.
    patch = .74*field(47) + .49*warp(field(20, 10)) + .34*clasts
    decay = gate(patch + .13*grit - .31*lenses, .28, 1.84)
    inclusions = field(1.85) + .38*grit + .18*dust
    salt = gate(inclusions + .45*clasts, 1.36, 2.46)
    pores = unit(.61*field(2.4) + .49*field(1.18) + .37*field(.63))
    solution = pores + .9*decay + .31*clasts
    pits = gate(solution, 2.06, 3.11)
    ledge = gate(solution, 1.48, 2.19) * (1-pits)
    wear = .5 + .235*(decay-decay.mean()) + .052*clasts + .037*grit
    wear += .44*pits - .114*ledge - .22*salt + .022*dust
    wear = np.clip(wear + .5-wear.mean(), 0., 1.)

    # Height in texel units. Periodic central differences preserve the
    # alignment of the pore floors, the weathered rims and their highlights.
    h = (.77*mineral - .51*decay + .105*clasts + .07*grit + .045*dust
         + .17*salt + .105*ledge - .84*pits)
    def slope(axis):
        return .5*(np.roll(h, 1, axis) - np.roll(h, -1, axis))
    nx, ny = slope(1), slope(0)
    scale = .5 / np.sqrt(1 + nx*nx + ny*ny)
    rgba = np.stack((.5+nx*scale, .5+ny*scale, mineral, wear), axis=-1)
    assert np.isfinite(rgba).all() and rgba.min() >= 0 and rgba.max() <= 1
    return np.rint(255*rgba).astype('u1')


if __name__ == '__main__':
    data = bake()
    assert data.shape == (N, N, 4) and data.nbytes == 4194304
    output = Path(__file__).with_name('Limestone.raw')
    output.write_bytes(data.tobytes())
    assert output.read_bytes() == data.tobytes()
    print(output.name, data.nbytes, sha256(data.tobytes()).hexdigest())
    print('RGBA mean', data.mean((0, 1)), 'std', data.std((0, 1)))
