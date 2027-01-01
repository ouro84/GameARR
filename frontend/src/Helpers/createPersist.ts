import { create, type StateCreator } from 'zustand';
import { persist, type PersistOptions } from 'zustand/middleware';

export const createPersist = <T>(
  name: string,
  state: StateCreator<T>,
  options: Omit<PersistOptions<T>, 'name' | 'storage'> = {}
) => {
  const instanceName =
    window.GameARR.instanceName.toLowerCase().replace(/ /g, '_') ?? 'sonarr';

  // The prefix keeps the keys apart from those of a Sonarr behind the same
  // reverse proxy, which shares the local storage.
  const finalName = `gamearr_${instanceName}_${name}`;

  return create(
    persist<T>(state, {
      ...options,
      name: finalName,
    })
  );
};
