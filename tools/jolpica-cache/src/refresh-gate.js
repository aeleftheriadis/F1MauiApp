const stateKey = 'refresh-state';
const pending = 'pending';

export async function runGatedRefresh(ctx, refresh, clock) {
  const claimed = await ctx.blockConcurrencyWhile(async () => {
    const state = await ctx.storage.get(stateKey);
    if (state === pending) {
      console.warn('Jolpica refresh blocked: pending claim');
      return false;
    }
    if (state !== undefined) {
      if (!Number.isFinite(state) || state < 0) throw new Error('Invalid refresh gate state');
      if (state > +clock()) return false;
    }
    await ctx.storage.put(stateKey, pending);
    return true;
  });

  // A failed refresh or settlement leaves the claim pending; never reopen it on error.
  if (claimed) await ctx.storage.put(stateKey, await refresh());
}
