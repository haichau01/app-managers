import { onlineManager } from '@tanstack/react-query'
import { afterEach, describe, expect, it } from 'vitest'
import { createQueryClient } from './queryClient'

afterEach(() => {
  onlineManager.setOnline(true)
})

describe('createQueryClient khi mÃ¡y bÃ¡o máº¥t máº¡ng', () => {
  it('váº«n gá»­i láº§n Ä‘á»c Ä‘á»ƒ lá»—i máº¡ng hiá»‡n ra, khÃ´ng treo á»Ÿ Ä‘ang táº£i', async () => {
    onlineManager.setOnline(false)
    const queryClient = createQueryClient()

    const result = queryClient.query({
      queryKey: ['offline-read'],
      queryFn: (): Promise<string> => Promise.reject(new Error('máº¥t máº¡ng')),
    })

    await expect(result).rejects.toThrow('máº¥t máº¡ng')
  })

  it('váº«n gá»­i láº§n ghi ngay, khÃ´ng Ä‘á»ƒ dÃ nh tá»± gá»­i khi cÃ³ máº¡ng láº¡i', async () => {
    onlineManager.setOnline(false)
    const queryClient = createQueryClient()
    const mutation = queryClient.getMutationCache().build(queryClient, {
      mutationFn: (): Promise<string> => Promise.reject(new Error('máº¥t máº¡ng')),
    })

    await expect(mutation.execute(undefined)).rejects.toThrow('máº¥t máº¡ng')
  })
})
