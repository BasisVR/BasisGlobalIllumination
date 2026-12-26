use basis_rt_protocol::*;

pub const GLOW_BYTES: u64 = MAX_EMITTERS as u64 * 4;

struct Ask { at: usize, offset: u64, power: f32, maps: u64 }

/// How much of the avatars' glowing meshes really glows, from the weighing of their triangles.
#[derive(Default)]
pub struct Glow { areas: std::collections::HashMap<usize, (f32, u64)>, asked: [Vec<Ask>; RING], pub share: f32 }

fn shared_exponent(bits: u32) -> f32 { (bits & 511).max((bits >> 9) & 511).max((bits >> 18) & 511) as f32 * 2f32.powi((bits >> 27) as i32 - 24) }

fn power(m: &Material) -> f32 { m.emission[0].max(m.emission[1]).max(m.emission[2]).max(0.0) + if m.emission2 != 0 { shared_exponent(m.emission2) } else { 0.0 } }

/// The textures a material's glow is read from: base colour, first map and mask, second map and mask.
fn textures(m: &Material) -> [i32; 5] {
    let map = if m.flags & MATERIAL_TILE_DISCARD != 0 { m.emission_texture as i16 as i32 } else { m.emission_texture };
    let bits = m.emission[3].to_bits();
    let mask = if bits & 0x4000_0000 != 0 { ((bits >> 8) & 0xfff) as i32 } else { -1 };
    let second = if m.emission2 != 0 { [((m.alpha_mode >> 2) & 0x1fff) as i32 - 1, ((m.alpha_mode >> 16) & 0x1fff) as i32 - 1] } else { [-1; 2] };
    [m.base_texture, map, mask, second[0], second[1]]
}

fn maps(m: &Material) -> u64 {
    let mut h = 0xcbf2_9ce4_8422_2325u64;
    for v in textures(m).iter().map(|v| *v as u32).chain([m.emission_texture as u32, m.emission[3].to_bits(), m.alpha_mode, m.flags & MATERIAL_TILE_DISCARD]).chain(m.emission_st.iter().chain(m.base_st.iter()).map(|v| v.to_bits())) { h = (h ^ v as u64).wrapping_mul(0x0000_0100_0000_01b3); }
    h
}

impl Glow {
    pub fn asked(&self, slot: usize) -> bool { !self.asked[slot].is_empty() }

    pub fn offsets(&self, slot: usize) -> impl Iterator<Item = u64> { self.asked[slot].iter().map(|a| a.offset) }

    pub fn forget(&mut self, at: usize) {
        self.areas.remove(&at);
        for slot in self.asked.iter_mut() { for a in slot.iter_mut().filter(|a| a.at == at) { a.power = 0.0; } }
    }

    pub fn ask(&mut self, slot: usize, at: usize, offset: u64, m: &Material, ready: impl Fn(u32) -> bool) {
        let power = power(m);
        if self.asked[slot].len() < MAX_EMITTERS && power > 0.0 && textures(m).iter().all(|t| *t < 0 || ready(*t as u32)) { self.asked[slot].push(Ask { at, offset, power, maps: maps(m) }); }
    }

    /// Takes over what a finished frame weighed; `raw` holds one sum an ask.
    pub fn absorb(&mut self, slot: usize, raw: *const u8) {
        for (i, a) in std::mem::take(&mut self.asked[slot]).into_iter().enumerate() {
            let sum = unsafe { (raw as *const f32).add(i).read_unaligned() };
            if a.power > 0.0 && sum >= 0.0 && sum.is_finite() { self.areas.insert(a.at, (sum / a.power, a.maps)); }
        }
    }

    /// The share of the avatars' glow, taken from their boxes (`glow_power`), that their surfaces really have. All of it until everything was weighed.
    pub fn measure(&mut self, slot: &Slot, submesh_at: impl Fn(u32) -> Option<usize>, bound: impl Fn(usize) -> Option<[f32; 6]>) {
        self.share = 1.0;
        let p = &slot.params;
        if !(p.glow_power > 0.0) { return; }
        let (instances, materials) = ((p.instance_count as usize).min(MAX_INSTANCES), (p.material_count as usize).min(MAX_MATERIALS));
        let mut total = 0.0f32;
        for e in &slot.emitters[..(p.emitter_count as usize).min(MAX_EMITTERS)] {
            if e.instance as usize >= instances { return; }
            let inst = &slot.instances[e.instance as usize];
            if inst.mask & MASK_AVATAR == 0 { continue; }
            let material = inst.material_base as usize + e.geometry as usize;
            if material >= materials { return; }
            let m = &slot.materials[material];
            let Some(at) = submesh_at(inst.mesh).map(|at| at + e.geometry as usize) else { return; };
            let t = &inst.transform;
            let whole = bound(at).filter(|b| b.iter().all(|v| v.is_finite())).map(|b| {
                let size: [f32; 3] = std::array::from_fn(|a| (0..3).map(|c| t[a * 4 + c].abs() * (b[3 + c] - b[c])).sum());
                size[0] * size[1] + size[1] * size[2] + size[0] * size[2]
            });
            let scale = (0..3).map(|c| (0..3).map(|a| t[a * 4 + c] * t[a * 4 + c]).sum::<f32>()).fold(0.0, f32::max);
            let glows = self.areas.get(&at).filter(|a| a.1 == maps(m)).map(|a| a.0 * scale);
            let Some(area) = (match (glows, whole) { (Some(a), Some(b)) => Some(a.min(b)), (a, b) => a.or(b) }) else { return; };
            total += power(m) * area;
        }
        let share = total / p.glow_power;
        if share.is_finite() { self.share = share.clamp(0.0, 1.0); }
    }
}

#[cfg(test)]
mod tests {
    use super::*;

    fn scene() -> Box<Slot> {
        let mut s: Box<Slot> = unsafe { Box::new_zeroed().assume_init() };
        s.params.instance_count = 1;
        s.params.material_count = 1;
        s.params.emitter_count = 1;
        s.instances[0] = Instance { transform: [2.0, 0.0, 0.0, 5.0, 0.0, 2.0, 0.0, 0.0, 0.0, 0.0, 2.0, 0.0], mask: MASK_AVATAR, ..Default::default() };
        s.materials[0] = Material { emission: [3.0, 1.0, 0.0, 0.0], base_texture: -1, emission_texture: 7, ..Default::default() };
        s.emitters[0] = Emitter { triangle_count: 100, cdf: 1.0, ..Default::default() };
        // A box of 2 x 2 x 2 metres in the world: 12 square metres of faces towards three sides.
        s.params.glow_power = 36.0;
        s
    }

    #[test]
    fn share_follows_the_weighed_surface() {
        let (mut s, mut g) = (scene(), Glow::default());
        let bound = |_: usize| Some([0.0, 0.0, 0.0, 1.0, 1.0, 1.0]);
        g.measure(&s, |_| Some(4), bound);
        assert!((g.share - 1.0).abs() < 1e-5);
        g.ask(1, 4, 0, &s.materials[0], |_| false);
        assert!(!g.asked(1));
        g.ask(1, 4, 0, &s.materials[0], |_| true);
        // 0.03 square metres at the full strength of 3, four times that at twice the size.
        g.absorb(1, [0.09f32].as_ptr() as *const u8);
        g.measure(&s, |_| Some(4), bound);
        assert!((g.share - 0.12 / 12.0).abs() < 1e-5, "{}", g.share);
        s.materials[0].emission_texture = 8;
        g.measure(&s, |_| Some(4), bound);
        assert!((g.share - 1.0).abs() < 1e-5);
        s.materials[0].emission_texture = 7;
        g.ask(1, 4, 0, &s.materials[0], |_| true);
        g.forget(4);
        g.absorb(1, [0.0f32].as_ptr() as *const u8);
        g.measure(&s, |_| Some(4), bound);
        assert!((g.share - 1.0).abs() < 1e-5);
        g.measure(&s, |_| Some(4), |_| None);
        assert_eq!(g.share, 1.0);
    }
}
