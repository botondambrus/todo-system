import React, { Suspense } from 'react';
import { Box, Spinner, Center, Heading, Button, Flex, Spacer, useToast, Container } from '@chakra-ui/react';
import { useNavigate } from 'react-router-dom';

const TodoApp = React.lazy(() => import('todoRemote/TodoApp'));

const Dashboard = () => {
    const navigate = useNavigate();
    const toast = useToast();

    const handleLogout = () => {
        localStorage.removeItem('token');
        toast({
            title: 'Logged Out',
            status: 'info',
            duration: 3000,
            isClosable: true,
        });
        navigate('/login');
        window.location.reload();
    };

    return (
        <Box minH="100vh" bg="gray.50">
            <Flex as="nav" align="center" justify="space-between" wrap="wrap" padding="1.5rem" bg="white" color="gray.600" boxShadow="sm">
                <Flex align="center" mr={5}>
                    <Heading as="h1" size="lg" letterSpacing={'-.1rem'}>
                        Todo Management
                    </Heading>
                </Flex>
                <Spacer />
                <Box>
                    <Button colorScheme="red" variant="outline" onClick={handleLogout}>
                        Logout
                    </Button>
                </Box>
            </Flex>

            <Container maxW="container.xl" py={8}>
                <Suspense fallback={<Center h="50vh"><Spinner size="xl" /></Center>}>
                    <TodoApp />
                </Suspense>
            </Container>
        </Box>
    );
};

export default Dashboard;
