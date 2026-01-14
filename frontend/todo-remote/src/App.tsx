import { ChakraProvider } from '@chakra-ui/react'
import TodoApp from './components/TodoApp'

function App() {
  return (
    <ChakraProvider>
      <TodoApp />
    </ChakraProvider>
  )
}

export default App
