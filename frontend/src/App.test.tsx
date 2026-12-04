import { render, screen } from '@testing-library/react'
import { describe, expect, it } from 'vitest'
import { App } from './App'

describe('App', () => {
  it('hiện tên ứng dụng', () => {
    render(<App />)

    expect(screen.getByRole('heading', { name: 'Quản lý rửa xe' })).toBeInTheDocument()
  })
})
